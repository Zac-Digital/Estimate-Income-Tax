import {test, expect} from '@playwright/test';

test.describe('Check Answers Submission', () => {
    test('Submitting check answers preserves displayed summary values', async ({page}) => {
        await test.step('Complete daily salary journey', async () => {
            await page.goto('/salary');
            await page.getByTestId('amount').fill('128.32');
            await page.getByLabel('Daily').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');
            await page.getByTestId('days-worked').fill('5');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');
            await page.getByLabel('Yes').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Submit check answers and verify values remain displayed', async () => {
            const [response] = await Promise.all([
                page.waitForResponse(r => r.url().endsWith('/check-answers') && r.request().method() === 'POST'),
                page.getByRole('button', { name: 'Calculate take-home pay' }).click(),
            ]);
            expect(response.status()).toBe(302);
            await expect(page).toHaveURL('/check-answers');
            await expect(page.getByTestId('gross-income')).toHaveText('£128.32 a day');
            await expect(page.getByTestId('days-worked-per-week')).toHaveText('5');
            await expect(page.getByTestId('over-state-pension-age')).toHaveText('Yes');
        });
    });
});
