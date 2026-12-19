import {test, expect} from '@playwright/test';

test.describe('Journey Guards', () => {
    test('Invalid edit from check answers stays on salary page', async ({page}) => {
        await test.step('Complete initial journey', async () => {
            await page.goto('/salary');
            await page.getByTestId('amount').fill('32768.64');
            await page.getByLabel('Yearly').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');
            await page.getByLabel('No').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Submit invalid salary when editing from check answers', async () => {
            await page.getByRole('link', { name: 'Change Gross income' }).click();
            await expect(page).toHaveURL('/salary');
            await page.getByTestId('amount').fill('invalid');
            const [response] = await Promise.all([
                page.waitForResponse(r => r.url().endsWith('/salary') && r.request().method() === 'POST'),
                page.getByTestId('button').click(),
            ]);
            expect(response.status()).toBe(200);
            await expect(page).toHaveURL('/salary');
        });
    });

    test('Invalid edit from check answers stays on days worked page', async ({page}) => {
        await test.step('Complete daily salary journey', async () => {
            await page.goto('/salary');
            await page.getByTestId('amount').fill('128.32');
            await page.getByLabel('Daily').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');
            await page.getByTestId('days-worked').fill('5');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');
            await page.getByLabel('No').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Submit out-of-range days when editing from check answers', async () => {
            await page.getByRole('link', { name: 'Change Days worked a week' }).click();
            await expect(page).toHaveURL('/days');
            await page.getByTestId('days-worked').fill('99');
            const [response] = await Promise.all([
                page.waitForResponse(r => r.url().endsWith('/days') && r.request().method() === 'POST'),
                page.getByTestId('button').click(),
            ]);
            expect(response.status()).toBe(200);
            await expect(page).toHaveURL('/days');
        });
    });

    test('HEAD request to check answers without session redirects', async ({request}) => {
        const response = await request.head('/check-answers', { maxRedirects: 0 });
        expect(response.status()).toBe(302);
    });
});
