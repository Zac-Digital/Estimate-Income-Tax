import {test, expect} from '@playwright/test';

test.describe('Journey Guards', () => {
    for (const path of ['/days', '/hours', '/state-pension']) {
        test(`HEAD request to ${path} without session redirects`, async ({request}) => {
            const response = await request.head(path, { maxRedirects: 0 });
            expect(response.status()).toBe(302);
        });
    }
});
