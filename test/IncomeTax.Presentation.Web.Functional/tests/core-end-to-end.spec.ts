import {test, expect} from '@playwright/test';

test.describe('Core End-To-End', () => {
    test('Required Only', async ({page}) => {
        await test.step('Start from Home Page', async () => {
            await page.goto('/');
            await page.getByTestId('button-start-now').click();
            await expect(page).toHaveURL('/salary');
        });

        await test.step('Enter Salary Information', async () => {
            await page.getByTestId('amount').fill('32768.64');
            await page.getByLabel('Yearly').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');
        });

        await test.step('Enter State Pension Information', async () => {
            await page.getByLabel('No').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Check Answers Page Contains Information', async () => {
            await expect(page.getByTestId('summary-row-gross-income'))
                .toContainText('£32,768.64 a year');
            await expect(page.getByTestId('summary-row-state-pension'))
                .toContainText('No');
        });
    });

    test('Required + Optional Days Worked / Week', async ({page}) => {
        await test.step('Start from Home Page', async () => {
            await page.goto('/');
            await page.getByTestId('button-start-now').click();
            await expect(page).toHaveURL('/salary');
        });

        await test.step('Enter Salary Information', async () => {
            await page.getByTestId('amount').fill('128.32');
            await page.getByLabel('Daily').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');
        });

        await test.step('Enter Days Worked Information', async () => {
            await page.getByTestId('days-worked').fill('5');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');
        });

        await test.step('Enter State Pension Information', async () => {
            await page.getByLabel('No').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Check Answers Page Contains Information', async () => {
            await expect(page.getByTestId('summary-row-gross-income'))
                .toContainText('£128.32 a day');
            await expect(page.getByTestId('summary-row-days-worked'))
                .toContainText('5');
            await expect(page.getByTestId('summary-row-state-pension'))
                .toContainText('No');
        });
    });

    test('Required + Optional Hours Worked / Week', async ({page}) => {
        await test.step('Start from Home Page', async () => {
            await page.goto('/');
            await page.getByTestId('button-start-now').click();
            await expect(page).toHaveURL('/salary');
        });

        await test.step('Enter Salary Information', async () => {
            await page.getByTestId('amount').fill('16.8');
            await page.getByLabel('Hourly').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/hours');
        });

        await test.step('Enter Hours Worked Information', async () => {
            await page.getByTestId('hours-worked').fill('40');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');
        });

        await test.step('Enter State Pension Information', async () => {
            await page.getByLabel('No').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Check Answers Page Contains Information', async () => {
            await expect(page.getByTestId('summary-row-gross-income'))
                .toContainText('£16.80 an hour');
            await expect(page.getByTestId('summary-row-hours-worked'))
                .toContainText('40');
            await expect(page.getByTestId('summary-row-state-pension'))
                .toContainText('No');
        });
    });

    test('Fractional Daily Pay and Whole-Pound Currency Formatting', async ({page}) => {
        await test.step('Enter currency-prefixed daily salary', async () => {
            await page.goto('/');
            await page.getByTestId('button-start-now').click();
            await expect(page).toHaveURL('/salary');

            await page.getByTestId('amount').fill('£450.00');
            await page.getByLabel('Daily').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');
        });

        await test.step('Enter fractional weekly days', async () => {
            await page.getByTestId('days-worked').fill('3.50');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');
        });

        await test.step('Complete State Pension and verify canonical formatting', async () => {
            await page.getByLabel('Yes').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');

            await expect(page.getByTestId('summary-row-gross-income')).toContainText('£450 a day');
            await expect(page.getByTestId('summary-row-days-worked')).toContainText('3.5');
            await expect(page.getByTestId('summary-row-state-pension')).toContainText('Yes');
        });

        await test.step('Verify pre-populated values strip trailing zero decimals and use clean URLs', async () => {
            await page.getByTestId('change-gross-income').click();
            await expect(page).toHaveURL('/salary');
            await expect(page.getByTestId('amount')).toHaveValue('450');
            await page.getByTestId('back-link').click();
            await expect(page).toHaveURL('/check-answers');

            await page.getByTestId('change-days-worked').click();
            await expect(page).toHaveURL('/days');
            await expect(page.getByTestId('days-worked')).toHaveValue('3.5');
            await page.getByTestId('back-link').click();
            await expect(page).toHaveURL('/check-answers');

            await page.getByTestId('change-state-pension').click();
            await expect(page).toHaveURL('/state-pension');
            await expect(page.getByLabel('Yes')).toBeChecked();
        });
    });

    test('Fractional Hourly Pay with Currency Prefix and Trailing Zero Trimming', async ({page}) => {
        await test.step('Enter currency-prefixed hourly salary', async () => {
            await page.goto('/');
            await page.getByTestId('button-start-now').click();
            await expect(page).toHaveURL('/salary');

            await page.getByTestId('amount').fill('£18.50');
            await page.getByLabel('Hourly').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/hours');
        });

        await test.step('Enter fractional weekly hours', async () => {
            await page.getByTestId('hours-worked').fill('37.50');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');
        });

        await test.step('Complete State Pension and verify canonical formatting', async () => {
            await page.getByLabel('No').click();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');

            await expect(page.getByTestId('summary-row-gross-income')).toContainText('£18.50 an hour');
            await expect(page.getByTestId('summary-row-hours-worked')).toContainText('37.5');
            await expect(page.getByTestId('summary-row-state-pension')).toContainText('No');
        });
    });
});
