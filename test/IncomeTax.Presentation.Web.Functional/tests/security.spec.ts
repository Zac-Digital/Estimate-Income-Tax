import {test, expect, APIResponse} from '@playwright/test';

const EXPECTED_PERMISSIONS_POLICY =
    'accelerometer=(), autoplay=(), camera=(), display-capture=(), encrypted-media=(), ' +
    'fullscreen=(), geolocation=(), gyroscope=(), magnetometer=(), microphone=(), midi=(), ' +
    'payment=(), picture-in-picture=(), publickey-credentials-get=(), screen-wake-lock=(), ' +
    'usb=(), web-share=()';

function assertCoreSecurityHeaders(response: APIResponse): string {
    const headers = response.headers();
    const headerEntries = response.headersArray();

    expect(headers['x-content-type-options']).toBe('nosniff');
    expect(headers['referrer-policy']).toBe('no-referrer');
    expect(headers['permissions-policy']).toBe(EXPECTED_PERMISSIONS_POLICY);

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

test.describe('HTTP Security Headers and Nonce CSP', () => {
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
});
