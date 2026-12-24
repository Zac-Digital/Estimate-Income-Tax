import {test, expect, APIResponse} from '@playwright/test';

const EXPECTED_PERMISSIONS_POLICY =
    'accelerometer=(), autoplay=(), camera=(), display-capture=(), encrypted-media=(), ' +
    'fullscreen=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), midi=(), ' +
    'payment=(), picture-in-picture=(), publickey-credentials-get=(), screen-wake-lock=(), ' +
    'usb=(), web-share=()';

function assertCoreSecurityHeaders(response: APIResponse): string {
    const headers = response.headers();
    const headerEntries = response.headersArray();

    expect(headers['server']).toBeUndefined();
    expect(headers['x-content-type-options']).toBe('nosniff');
    expect(headers['referrer-policy']).toBe('no-referrer');
    expect(headers['permissions-policy']).toBe(EXPECTED_PERMISSIONS_POLICY);
    expect(headers['strict-transport-security']).toBe('max-age=31536000; includeSubDomains');
    expect(headers['strict-transport-security']).not.toContain('preload');

    const xFrameOptions = headerEntries.filter(header => header.name.toLowerCase() === 'x-frame-options');
    expect(xFrameOptions).toHaveLength(1);
    expect(xFrameOptions[0].value).toBe('DENY');

    const csp = headers['content-security-policy'];
    expect(csp).toBeDefined();
    const nonceMatch = /script-src 'self' 'nonce-([A-Za-z0-9_-]+)'/.exec(csp);
    expect(nonceMatch).not.toBeNull();
    const nonce = nonceMatch![1];
    expect(Buffer.from(nonce, 'base64url')).toHaveLength(16);

    const expectedCsp =
        "default-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'none'; object-src 'none'; " +
        `script-src 'self' 'nonce-${nonce}'; style-src 'self'; img-src 'self'; font-src 'self'; ` +
        'manifest-src \'self\'; upgrade-insecure-requests';
    expect(csp).toBe(expectedCsp);

    return nonce;
}

function extractAntiforgeryToken(html: string): string {
    const match = /name="__RequestVerificationToken"[^>]*value="([^"]+)"/.exec(html);
    expect(match).not.toBeNull();
    return match![1];
}

test.describe('HTTP, Cookie, and Container Security Hardening', () => {
    for (const [route, expectedStatus] of [
        ['/', 200],
        ['/salary', 200],
        ['/does-not-exist', 404],
        ['/error/500', 500],
    ] as const) {
        test(`${route} (${expectedStatus}) sends core security headers, nonce CSP matching inline scripts, and no-store`, async ({request}) => {
            const response = await request.get(route, { maxRedirects: 0 });
            expect(response.status()).toBe(expectedStatus);

            const nonce = assertCoreSecurityHeaders(response);
            expect(response.headers()['cache-control']).toBe('no-store');

            const body = await response.text();
            const scriptTags = [...body.matchAll(/<script\b([^>]*)>/g)];
            expect(scriptTags).toHaveLength(2);
            for (const scriptTag of scriptTags) {
                expect(scriptTag[1]).toContain(`nonce="${nonce}"`);
            }
        });
    }

    test('CSP nonces are unique per request and inline scripts run without CSP violations', async ({page, request}) => {
        const firstResponse = await request.get('/salary');
        const secondResponse = await request.get('/salary');
        const firstNonce = assertCoreSecurityHeaders(firstResponse);
        const secondNonce = assertCoreSecurityHeaders(secondResponse);
        expect(firstNonce).not.toBe(secondNonce);

        const cspViolations: string[] = [];
        await page.addInitScript(() => {
            document.addEventListener('securitypolicyviolation', event => {
                (window as unknown as { __cspViolations?: string[] }).__cspViolations ??= [];
                (window as unknown as { __cspViolations: string[] }).__cspViolations.push(
                    `${event.violatedDirective}:${event.blockedURI}`);
            });
        });
        page.on('console', message => {
            if (message.type() === 'error' && message.text().toLowerCase().includes('content security policy')) {
                cspViolations.push(message.text());
            }
        });

        await page.goto('/salary');
        await expect(page.locator('body')).toHaveClass(/govuk-frontend-supported/);

        const pageViolations = await page.evaluate(
            () => (window as unknown as { __cspViolations?: string[] }).__cspViolations ?? []);
        expect([...cspViolations, ...pageViolations]).toEqual([]);
    });

    test('Redirect responses send security headers and Cache-Control: no-store', async ({request}) => {
        const response = await request.get('/state-pension', { maxRedirects: 0 });
        expect(response.status()).toBe(302);
        assertCoreSecurityHeaders(response);
        expect(response.headers()['cache-control']).toBe('no-store');
    });

    for (const assetPath of ['/css/govuk-frontend.min.css', '/js/govuk-frontend.min.js']) {
        test(`Static asset ${assetPath} keeps caching without no-store on 200 and 304`, async ({request}) => {
            const response = await request.get(assetPath);
            expect(response.status()).toBe(200);
            assertCoreSecurityHeaders(response);
            expect((response.headers()['cache-control'] ?? '').toLowerCase()).not.toContain('no-store');

            const etag = response.headers()['etag'];
            expect(etag).toBeDefined();

            const conditionalResponse = await request.get(assetPath, {
                headers: { 'If-None-Match': etag },
            });
            expect(conditionalResponse.status()).toBe(304);
            assertCoreSecurityHeaders(conditionalResponse);
            expect((conditionalResponse.headers()['cache-control'] ?? '').toLowerCase()).not.toContain('no-store');
        });
    }

    test('Antiforgery and journey cookies use __Host- prefix with strict host-only attributes', async ({request}) => {
        const getResponse = await request.get('/salary');
        expect(getResponse.status()).toBe(200);

        const antiforgeryCookies = getResponse
            .headersArray()
            .filter(header => header.name.toLowerCase() === 'set-cookie' &&
                header.value.startsWith('__Host-IncomeTax.Antiforgery='));
        expect(antiforgeryCookies).toHaveLength(1);
        const antiforgeryHeader = antiforgeryCookies[0].value.toLowerCase();
        expect(antiforgeryHeader).toContain('httponly');
        expect(antiforgeryHeader).toContain('secure');
        expect(antiforgeryHeader).toContain('path=/');
        expect(antiforgeryHeader).toContain('samesite=strict');
        expect(antiforgeryHeader).not.toContain('domain=');

        const token = extractAntiforgeryToken(await getResponse.text());
        const postResponse = await request.post('/salary', {
            form: {
                __RequestVerificationToken: token,
                Amount: '35000',
                Period: 'Year',
            },
            maxRedirects: 0,
        });
        expect(postResponse.status()).toBe(302);

        const journeyCookies = postResponse
            .headersArray()
            .filter(header => header.name.toLowerCase() === 'set-cookie' &&
                header.value.startsWith('__Host-IncomeTax.Journey='));
        expect(journeyCookies).toHaveLength(1);
        const journeyHeader = journeyCookies[0].value.toLowerCase();
        expect(journeyHeader).toContain('httponly');
        expect(journeyHeader).toContain('secure');
        expect(journeyHeader).toContain('path=/');
        expect(journeyHeader).toContain('samesite=lax');
        expect(journeyHeader).not.toContain('domain=');
    });

    test('POST exceeding 16 KB body limit returns 413 without Server header', async ({request}) => {
        const oversizedBody = `Amount=${'9'.repeat(17 * 1024)}`;
        const response = await request.post('/salary', {
            headers: { 'content-type': 'application/x-www-form-urlencoded' },
            data: oversizedBody,
            maxRedirects: 0,
        });

        expect(response.status()).toBe(413);
        expect(response.headers()['server']).toBeUndefined();
    });

    test('POST exceeding 256-byte form value limit returns 400 GOV.UK error page without echoing input', async ({request}) => {
        const getResponse = await request.get('/salary');
        const token = extractAntiforgeryToken(await getResponse.text());
        const oversizedMarker = `OVERSIZED_VALUE_MARKER_${'9'.repeat(260)}`;

        const response = await request.post('/salary', {
            form: {
                __RequestVerificationToken: token,
                Amount: oversizedMarker,
                Period: 'Year',
            },
            maxRedirects: 0,
        });

        expect(response.status()).toBe(400);
        assertCoreSecurityHeaders(response);
        expect(response.headers()['cache-control']).toBe('no-store');

        const body = await response.text();
        expect(body).toContain('Sorry, there is a problem with the service');
        expect(body).not.toContain('OVERSIZED_VALUE_MARKER_');
    });

    test('POST exceeding 256-byte form value limit with RequestVerificationToken header returns 400 with HSTS and core security headers', async ({request}) => {
        const getResponse = await request.get('/salary');
        const token = extractAntiforgeryToken(await getResponse.text());
        const oversizedMarker = `HEADER_TOKEN_OVERSIZED_MARKER_${'9'.repeat(260)}`;

        const response = await request.post('/salary', {
            headers: {
                RequestVerificationToken: token,
            },
            form: {
                Amount: oversizedMarker,
                Period: 'Year',
            },
            maxRedirects: 0,
        });

        expect(response.status()).toBe(400);
        assertCoreSecurityHeaders(response);
        expect(response.headers()['cache-control']).toBe('no-store');

        const body = await response.text();
        expect(body).toContain('Sorry, there is a problem with the service');
        expect(body).not.toContain('HEADER_TOKEN_OVERSIZED_MARKER_');
    });

    test('POST exceeding 16 form fields returns 400 GOV.UK error page', async ({request}) => {
        const getResponse = await request.get('/salary');
        const token = extractAntiforgeryToken(await getResponse.text());

        const form: Record<string, string> = {
            __RequestVerificationToken: token,
            Amount: '35000',
            Period: 'Year',
        };
        for (let index = 1; index <= 15; index++) {
            form[`ExtraField${index}`] = '1';
        }

        const response = await request.post('/salary', {
            form,
            maxRedirects: 0,
        });

        expect(response.status()).toBe(400);
        assertCoreSecurityHeaders(response);
        expect(response.headers()['cache-control']).toBe('no-store');

        const body = await response.text();
        expect(body).toContain('Sorry, there is a problem with the service');
    });
});
