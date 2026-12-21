import {test, expect, Page} from '@playwright/test';

const SERVICE_NAME = 'Estimate your Income Tax for the current year';

async function expectShellCompliance(page: Page, expectedTitle: string, expectedBackHref: string | null) {
    await expect(page).toHaveTitle(expectedTitle);

    const serviceNav = page.getByTestId('service-navigation');
    await expect(serviceNav).toBeVisible();
    await expect(serviceNav.getByRole('link', { name: SERVICE_NAME })).toHaveAttribute('href', '/');

    const html = await page.content();
    expect(html).not.toContain('data-module="govuk-header"');
    expect(html).not.toContain('src="/js/govuk-frontend.min.js"');
    expect(html.match(/<script\s+type="module">/g) ?? []).toHaveLength(1);
    expect(html).toMatch(/<meta\s+property="og:image"\s+content="https:\/\/[^"]+\/assets\/images\/govuk-opengraph-image\.png"\s*\/?>/);

    const backLink = page.getByTestId('back-link');
    if (expectedBackHref === null) {
        await expect(backLink).toHaveCount(0);
    } else {
        await expect(backLink).toBeVisible();
        await expect(backLink).toHaveAttribute('href', expectedBackHref);
    }
}

test.describe('Validation and GOV.UK navigation shell', () => {
    test('Start page renders compliant shell without back link', async ({page}) => {
        await page.goto('/');
        await expectShellCompliance(page, `${SERVICE_NAME} - GOV.UK`, null);
        await expect(page.locator('body')).toHaveClass(/js-enabled/);
        await expect(page.locator('body')).toHaveClass(/govuk-frontend-supported/);
        await expect(page.getByRole('heading', { level: 1, name: SERVICE_NAME })).toBeVisible();
    });

    test('Salary form renders accessible validation errors in DOM order and preserves raw input', async ({page}) => {
        await page.goto('/salary');
        await expectShellCompliance(page, `How much are you paid? - ${SERVICE_NAME} - GOV.UK`, '/');
        await expect(page.getByRole('heading', { level: 1, name: 'How much are you paid?', exact: true })).toHaveClass(/govuk-heading-xl/);
        await expect(page.locator('#period')).toHaveAttribute('data-testid', 'period-1');

        await test.step('Blank submit shows both errors in DOM order with HTTP 200 and focus management', async () => {
            const [response] = await Promise.all([
                page.waitForResponse(r => new URL(r.url()).pathname === '/salary' && r.request().method() === 'POST'),
                page.getByTestId('button').click(),
            ]);
            expect(response.status()).toBe(200);
            await expect(page).toHaveURL('/salary');
            await expectShellCompliance(page, `Error: How much are you paid? - ${SERVICE_NAME} - GOV.UK`, '/');

            const errorSummary = page.getByTestId('error-summary');
            await expect(errorSummary).toBeVisible();
            await expect(errorSummary).toBeFocused();
            await expect(errorSummary.getByRole('heading', { name: 'There is a problem' })).toBeVisible();

            const summaryLinks = errorSummary.getByRole('link');
            await expect(summaryLinks).toHaveCount(2);
            await expect(summaryLinks.nth(0)).toHaveText('Enter your gross income');
            await expect(summaryLinks.nth(0)).toHaveAttribute('href', '#amount');
            await expect(summaryLinks.nth(1)).toHaveText('Select how often you are paid this amount');
            await expect(summaryLinks.nth(1)).toHaveAttribute('href', '#period');

            await summaryLinks.nth(0).click();
            await expect(page.locator('#amount')).toBeFocused();
            await summaryLinks.nth(1).click();
            await expect(page.locator('#period')).toBeFocused();

            await expect(page.getByTestId('amount')).toHaveAttribute('aria-describedby', 'amount-hint amount-error');
            await expect(page.locator('#amount-error')).toContainText('Error: Enter your gross income');
            await expect(page.locator('fieldset[aria-describedby="period-error"]')).toBeVisible();
            await expect(page.locator('#period-error')).toContainText('Error: Select how often you are paid this amount');
        });

        await test.step('Valid amount with missing period shows only period error and preserves amount', async () => {
            await page.getByTestId('amount').fill('£35,000');
            const [response] = await Promise.all([
                page.waitForResponse(r => new URL(r.url()).pathname === '/salary' && r.request().method() === 'POST'),
                page.getByTestId('button').click(),
            ]);
            expect(response.status()).toBe(200);
            await expect(page).toHaveURL('/salary');
            await expect(page).toHaveTitle(`Error: How much are you paid? - ${SERVICE_NAME} - GOV.UK`);
            await expect(page.getByTestId('amount')).toHaveValue('£35,000');
            await expect(page.getByTestId('amount')).toHaveAttribute('aria-describedby', 'amount-hint');
            await expect(page.locator('#amount-error')).toHaveCount(0);

            const summaryLinks = page.getByTestId('error-summary').getByRole('link');
            await expect(summaryLinks).toHaveCount(1);
            await expect(summaryLinks.first()).toHaveText('Select how often you are paid this amount');
            await expect(summaryLinks.first()).toHaveAttribute('href', '#period');
            await expect(page.locator('fieldset[aria-describedby="period-error"]')).toBeVisible();
            await expect(page.locator('#period-error')).toContainText('Error: Select how often you are paid this amount');
        });

        await test.step('Malformed, >2dp, and out-of-range amounts preserve raw text with single error', async () => {
            const invalidCases: Array<[string, string]> = [
                ['1e2', 'Gross amount must be a number, like 35000 or 18.50'],
                ['+100', 'Gross amount must be a number, like 35000 or 18.50'],
                ['1,2.5', 'Gross amount must be a number, like 35000 or 18.50'],
                ['100.000', 'Gross amount must have 2 decimal places or fewer, like 18.50'],
                ['0', 'Gross amount must be £0.01 or more'],
                ['-10', 'Gross amount must be £0.01 or more'],
                ['10000000', 'Gross amount must be £9,999,999.99 or less'],
            ];

            for (const [rawValue, expectedError] of invalidCases) {
                await page.getByTestId('amount').fill(rawValue);
                await page.getByLabel('Yearly').check();
                await page.getByTestId('button').click();

                await expect(page).toHaveTitle(`Error: How much are you paid? - ${SERVICE_NAME} - GOV.UK`);
                await expect(page.getByTestId('amount')).toHaveValue(rawValue);
                await expect(page.getByLabel('Yearly')).toBeChecked();

                const summaryLinks = page.getByTestId('error-summary').getByRole('link');
                await expect(summaryLinks).toHaveCount(1);
                await expect(summaryLinks.first()).toHaveText(expectedError);
                await expect(summaryLinks.first()).toHaveAttribute('href', '#amount');
                await expect(page.locator('#amount-error')).toContainText(`Error: ${expectedError}`);
                await expect(page.locator('fieldset[aria-describedby]')).toHaveCount(0);
            }
        });
    });

    test('Days worked form supports fractional decimals and renders accessible errors', async ({page}) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('£450.00');
        await page.getByLabel('Daily').check();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/days');

        await expectShellCompliance(page, `How many days a week do you usually work? - ${SERVICE_NAME} - GOV.UK`, '/salary');
        await expect(page.getByTestId('days-worked')).toHaveAttribute('inputmode', 'decimal');
        await expect(page.getByTestId('days-worked')).toHaveClass(/govuk-input--width-3/);
        await expect(page.locator('#days-worked-hint')).toHaveText(
            'If you do not know, an approximate number is fine. You can enter decimals, for example 3.5.'
        );

        const invalidCases: Array<[string, string]> = [
            ['', 'Enter how many days a week you usually work'],
            ['3,5', 'Days worked a week must be a number, like 5 or 3.5'],
            ['3.555', 'Days worked a week must have 2 decimal places or fewer, like 3.5'],
            ['0.99', 'Days worked a week must be between 1 and 7'],
            ['7.01', 'Days worked a week must be between 1 and 7'],
        ];

        for (const [rawValue, expectedError] of invalidCases) {
            await page.getByTestId('days-worked').fill(rawValue);
            await page.getByTestId('button').click();

            await expect(page).toHaveTitle(`Error: How many days a week do you usually work? - ${SERVICE_NAME} - GOV.UK`);
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/salary');
            await expect(page.getByTestId('days-worked')).toHaveValue(rawValue);
            await expect(page.getByTestId('days-worked')).toHaveAttribute('aria-describedby', 'days-worked-hint days-worked-error');
            const summaryLink = page.getByTestId('error-summary').getByRole('link', { name: expectedError });
            await expect(summaryLink).toHaveAttribute('href', '#days-worked');
            await expect(page.locator('#days-worked-error')).toContainText(`Error: ${expectedError}`);
        }

        await page.getByTestId('error-summary').getByRole('link').first().click();
        await expect(page.locator('#days-worked')).toBeFocused();

        await page.getByTestId('days-worked').fill('3.50');
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await expectShellCompliance(page, `Are you over the State Pension age? - ${SERVICE_NAME} - GOV.UK`, '/days');
    });

    test('Hours worked form supports fractional decimals and renders accessible errors', async ({page}) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('£18.50');
        await page.getByLabel('Hourly').check();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/hours');

        await expectShellCompliance(page, `How many hours a week do you usually work? - ${SERVICE_NAME} - GOV.UK`, '/salary');
        await expect(page.getByTestId('hours-worked')).toHaveAttribute('inputmode', 'decimal');
        await expect(page.getByTestId('hours-worked')).toHaveClass(/govuk-input--width-4/);
        await expect(page.locator('#hours-worked-hint')).toHaveText(
            'If you do not know, an approximate number is fine. You can enter decimals, for example 37.5.'
        );

        const invalidCases: Array<[string, string]> = [
            ['', 'Enter how many hours a week you usually work'],
            ['4e1', 'Hours worked a week must be a number, like 40 or 37.5'],
            ['37.555', 'Hours worked a week must have 2 decimal places or fewer, like 37.5'],
            ['0.99', 'Hours worked a week must be between 1 and 168'],
            ['168.01', 'Hours worked a week must be between 1 and 168'],
        ];

        for (const [rawValue, expectedError] of invalidCases) {
            await page.getByTestId('hours-worked').fill(rawValue);
            await page.getByTestId('button').click();

            await expect(page).toHaveTitle(`Error: How many hours a week do you usually work? - ${SERVICE_NAME} - GOV.UK`);
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/salary');
            await expect(page.getByTestId('hours-worked')).toHaveValue(rawValue);
            await expect(page.getByTestId('hours-worked')).toHaveAttribute('aria-describedby', 'hours-worked-hint hours-worked-error');
            await expect(page.getByTestId('error-summary').getByRole('link', { name: expectedError }))
                .toHaveAttribute('href', '#hours-worked');
            await expect(page.locator('#hours-worked-error')).toContainText(`Error: ${expectedError}`);
        }

        await page.getByTestId('error-summary').getByRole('link').first().click();
        await expect(page.locator('#hours-worked')).toBeFocused();

        await page.getByTestId('hours-worked').fill('37.50');
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await expectShellCompliance(page, `Are you over the State Pension age? - ${SERVICE_NAME} - GOV.UK`, '/hours');
    });

    test('State Pension form renders accessible validation error on blank submit', async ({page}) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('50,000');
        await page.getByLabel('Yearly').check();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');

        await expectShellCompliance(page, `Are you over the State Pension age? - ${SERVICE_NAME} - GOV.UK`, '/salary');
        await expect(page.locator('#pensioner')).toHaveAttribute('data-testid', 'pensioner-1');
        await expect(page.locator('fieldset[aria-describedby]')).toHaveCount(0);

        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await expectShellCompliance(page, `Error: Are you over the State Pension age? - ${SERVICE_NAME} - GOV.UK`, '/salary');
        const pensionErrorLink = page.getByTestId('error-summary').getByRole('link', {
            name: 'Select yes if you are over the State Pension age'
        });
        await expect(pensionErrorLink).toHaveAttribute('href', '#pensioner');
        await pensionErrorLink.click();
        await expect(page.locator('#pensioner')).toBeFocused();
        await expect(page.locator('fieldset[aria-describedby="pensioner-error"]')).toBeVisible();
        await expect(page.locator('#pensioner-error')).toContainText('Error: Select yes if you are over the State Pension age');
    });

    test('Change-mode Back links use clean URLs, survive invalid POSTs, and fall back when incomplete', async ({page}) => {
        await test.step('Incomplete journey change route redirects to clean /salary with linear Back link', async () => {
            await page.goto('/check-answers/change/salary');
            await expect(page).toHaveURL('/salary');
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/');
        });

        await test.step('Unknown change route returns HTTP 404', async () => {
            const response = await page.request.get('/check-answers/change/unknown');
            expect(response.status()).toBe(404);
        });

        await test.step('Complete hourly journey to Check your answers', async () => {
            await page.getByTestId('amount').fill('£18.50');
            await page.getByLabel('Hourly').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/hours');

            await page.getByTestId('hours-worked').fill('37.50');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');

            await page.getByLabel('No').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');

            await expectShellCompliance(page, `Check your answers - ${SERVICE_NAME} - GOV.UK`, '/state-pension');
            const yourIncomeHeading = page.getByRole('heading', { level: 2, name: 'Your income', exact: true });
            const optionalHeading = page.getByRole('heading', { level: 2, name: 'Additional questions (optional)', exact: true });
            await expect(yourIncomeHeading).toBeVisible();
            await expect(yourIncomeHeading).toHaveClass(/govuk-heading-m/);
            await expect(optionalHeading).toBeVisible();
            await expect(optionalHeading).toHaveClass(/govuk-heading-m/);
            await expect(page.getByTestId('summary-row-tax-code')).toContainText('Tax code');
        });

        await test.step('Linear Back link from Check your answers returns to prior step without looping', async () => {
            await page.getByTestId('back-link').click();
            await expect(page).toHaveURL('/state-pension');
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/hours');
            await page.goto('/check-answers');
        });

        await test.step('Mismatched optional change route redirects cleanly to /check-answers', async () => {
            await page.goto('/check-answers/change/days');
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Change hours lands on clean /hours and preserves Back link to /check-answers across invalid submit', async () => {
            await page.getByRole('link', { name: 'Change hours worked a week', exact: true }).click();
            await expect(page).toHaveURL('/hours');
            await expect(page.getByTestId('hours-worked')).toHaveValue('37.5');
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');

            await page.getByTestId('hours-worked').fill('180');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/hours');
            await expect(page.getByTestId('error-summary')).toBeVisible();
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');

            await page.getByTestId('back-link').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Change gross income lands on clean /salary and preserves Back link to /check-answers across invalid submit', async () => {
            await page.getByRole('link', { name: 'Change gross income', exact: true }).click();
            await expect(page).toHaveURL('/salary');
            await expect(page.getByTestId('amount')).toHaveValue('18.50');
            await expect(page.getByLabel('Hourly')).toBeChecked();
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');

            await page.getByTestId('amount').fill('abc');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/salary');
            await expect(page.getByTestId('error-summary')).toBeVisible();
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');

            await page.getByTestId('back-link').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Returning to Start page clears change mode so linear Back link resumes', async () => {
            await page.getByRole('link', { name: 'Change gross income', exact: true }).click();
            await expect(page).toHaveURL('/salary');
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');

            await page.getByTestId('service-navigation').getByRole('link', { name: SERVICE_NAME }).click();
            await expect(page).toHaveURL('/');
            await page.getByTestId('button-start-now').click();
            await expect(page).toHaveURL('/salary');
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/');

            await page.goto('/check-answers');
        });

        await test.step('Change State Pension lands on clean /state-pension, pre-populates answer, and links Back to /check-answers', async () => {
            await page.getByRole('link', { name: 'Change whether you are over State Pension age', exact: true }).click();
            await expect(page).toHaveURL('/state-pension');
            await expect(page.getByLabel('No')).toBeChecked();
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');
            await page.getByTestId('back-link').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Change days worked lands on clean /days and preserves Back link to /check-answers across invalid submit', async () => {
            await page.getByRole('link', { name: 'Change gross income', exact: true }).click();
            await expect(page).toHaveURL('/salary');
            await page.getByTestId('amount').fill('450');
            await page.getByLabel('Daily').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/salary');

            await page.getByTestId('days-worked').fill('3.50');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');

            await page.getByRole('link', { name: 'Change days worked a week', exact: true }).click();
            await expect(page).toHaveURL('/days');
            await expect(page.getByTestId('days-worked')).toHaveValue('3.5');
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');

            await page.getByTestId('days-worked').fill('8');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');
            await expect(page.getByTestId('error-summary')).toBeVisible();
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');

            await page.getByTestId('back-link').click();
            await expect(page).toHaveURL('/check-answers');
        });
    });
});

test.describe('Validation and navigation (JavaScript disabled)', () => {
    test.use({ javaScriptEnabled: false });

    test('Forms validate, recover, and preserve server-side Back links without JavaScript', async ({page}) => {
        await test.step('Start page and Salary validation without JS', async () => {
            await page.goto('/');
            await expectShellCompliance(page, `${SERVICE_NAME} - GOV.UK`, null);
            await page.getByTestId('button-start-now').click();
            await expect(page).toHaveURL('/salary');
            await expectShellCompliance(page, `How much are you paid? - ${SERVICE_NAME} - GOV.UK`, '/');

            await page.getByTestId('button').click();
            await expectShellCompliance(page, `Error: How much are you paid? - ${SERVICE_NAME} - GOV.UK`, '/');
            await expect(page.getByTestId('error-summary').getByRole('link', { name: 'Enter your gross income' }))
                .toHaveAttribute('href', '#amount');
            await expect(page.getByTestId('error-summary').getByRole('link', { name: 'Select how often you are paid this amount' }))
                .toHaveAttribute('href', '#period');

            await page.getByTestId('amount').fill('£450');
            await page.getByLabel('Daily').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');
            await expectShellCompliance(page, `How many days a week do you usually work? - ${SERVICE_NAME} - GOV.UK`, '/salary');
            await page.getByTestId('back-link').click();
            await expect(page).toHaveURL('/salary');

            await page.getByTestId('amount').fill('£18.50');
            await page.getByLabel('Hourly').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/hours');
        });

        await test.step('Hours validation and fractional submission without JS', async () => {
            await expectShellCompliance(page, `How many hours a week do you usually work? - ${SERVICE_NAME} - GOV.UK`, '/salary');
            await page.getByTestId('hours-worked').fill('180');
            await page.getByTestId('button').click();
            await expectShellCompliance(page, `Error: How many hours a week do you usually work? - ${SERVICE_NAME} - GOV.UK`, '/salary');
            await expect(page.getByTestId('hours-worked')).toHaveValue('180');

            await page.getByTestId('hours-worked').fill('37.50');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');
        });

        await test.step('State Pension validation and Check Answers Change-mode Back link without JS', async () => {
            await expectShellCompliance(page, `Are you over the State Pension age? - ${SERVICE_NAME} - GOV.UK`, '/hours');
            await page.getByTestId('button').click();
            await expectShellCompliance(page, `Error: Are you over the State Pension age? - ${SERVICE_NAME} - GOV.UK`, '/hours');

            await page.getByLabel('No').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');
            await expectShellCompliance(page, `Check your answers - ${SERVICE_NAME} - GOV.UK`, '/state-pension');
            await expect(page.getByTestId('summary-row-gross-income')).toContainText('£18.50 an hour');
            await expect(page.getByTestId('summary-row-hours-worked')).toContainText('37.5');

            await page.getByRole('link', { name: 'Change hours worked a week', exact: true }).click();
            await expect(page).toHaveURL('/hours');
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');

            await page.getByTestId('hours-worked').fill('0');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/hours');
            await expect(page.getByTestId('error-summary')).toBeVisible();
            await expect(page.getByTestId('back-link')).toHaveAttribute('href', '/check-answers');

            await page.getByTestId('back-link').click();
            await expect(page).toHaveURL('/check-answers');
        });
    });
});
