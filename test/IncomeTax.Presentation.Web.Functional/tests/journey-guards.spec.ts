import {test, expect} from '@playwright/test';

test.describe('Journey Guards', () => {
    for (const path of ['/days', '/hours', '/state-pension']) {
        test(`HEAD request to ${path} without session redirects`, async ({request}) => {
            const response = await request.head(path, { maxRedirects: 0 });
            expect(response.status()).toBe(302);
        });

        for (const method of ['OPTIONS', 'PUT', 'DELETE', 'PATCH']) {
            test(`${method} request to ${path} returns 405 Method Not Allowed`, async ({request}) => {
                const response = await request.fetch(path, { method, maxRedirects: 0 });
                expect(response.status()).toBe(405);
                expect(response.headers()['allow']).toBe('GET, HEAD, POST');
            });
        }
    }

    test('tampered journey cookie redirects to /salary and clears the cookie', async ({request}) => {
        const response = await request.get('/state-pension', {
            headers: { cookie: '.IncomeTax.Journey=tampered-invalid-payload' },
            maxRedirects: 0,
        });

        expect(response.status()).toBe(302);
        expect(response.headers()['location']).toBe('/salary');
        expect(response.headers()['set-cookie']).toContain('.IncomeTax.Journey=;');
    });

    test('submitting /salary sets an encrypted, hardened journey session cookie', async ({page, context}) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('32768.64');
        await page.getByLabel('Yearly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');

        const cookies = await context.cookies();
        const journeyCookie = cookies.find(cookie => cookie.name === '.IncomeTax.Journey');
        expect(journeyCookie).toBeDefined();
        expect(journeyCookie?.httpOnly).toBe(true);
        expect(journeyCookie?.secure).toBe(true);
        expect(journeyCookie?.sameSite).toBe('Lax');
        expect(journeyCookie?.expires).toBe(-1);
        expect(journeyCookie?.value).not.toContain('32768');
        expect(cookies.find(cookie => cookie.name === '.AspNetCore.Session')).toBeUndefined();
    });
});
