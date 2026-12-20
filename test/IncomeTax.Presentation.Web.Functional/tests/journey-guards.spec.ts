import {test, expect} from '@playwright/test';

test.describe('Journey Guards', () => {
    for (const path of ['/days', '/hours', '/state-pension']) {
        test(`HEAD request to ${path} without session redirects`, async ({request}) => {
            const response = await request.head(path, { maxRedirects: 0 });
            expect(response.status()).toBe(302);
        });

        test(`OPTIONS request to ${path} returns 405 Method Not Allowed`, async ({request}) => {
            const response = await request.fetch(path, { method: 'OPTIONS', maxRedirects: 0 });
            expect(response.status()).toBe(405);
            expect(response.headers()['allow']).toBe('GET, HEAD, POST');
        });
    }
});
