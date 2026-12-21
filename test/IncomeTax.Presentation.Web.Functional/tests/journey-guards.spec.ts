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

    test('Optional route guards, period switching, and Change fast-forward', async ({page}) => {
        await test.step('Complete Daily journey and enforce optional route guards', async () => {
            await page.goto('/salary');
            await page.getByTestId('amount').fill('450');
            await page.getByLabel('Daily').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');

            await page.goto('/hours');
            await expect(page).toHaveURL('/salary');

            await page.goto('/state-pension');
            await expect(page).toHaveURL('/days');

            await page.getByTestId('days-worked').fill('3.5');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/state-pension');

            await page.goto('/check-answers');
            await expect(page).toHaveURL('/state-pension');

            await page.getByLabel('Yes').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');
        });

        await test.step('Switching Daily to Yearly evicts DaysWorked and fast-forwards to Check Answers', async () => {
            await page.getByTestId('change-gross-income').click();
            await expect(page).toHaveURL('/salary');
            await page.getByTestId('amount').fill('55000');
            await page.getByLabel('Yearly').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');

            await expect(page.getByTestId('summary-row-gross-income')).toContainText('£55,000 a year');
            await expect(page.getByTestId('summary-row-days-worked')).toHaveCount(0);
            await expect(page.getByTestId('summary-row-hours-worked')).toHaveCount(0);
            await expect(page.getByTestId('summary-row-state-pension')).toContainText('Yes');
        });

        await test.step('Switching Yearly to Hourly requires /hours then fast-forwards to Check Answers', async () => {
            await page.getByTestId('change-gross-income').click();
            await expect(page).toHaveURL('/salary');
            await page.getByTestId('amount').fill('20');
            await page.getByLabel('Hourly').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/hours');

            await page.getByTestId('hours-worked').fill('37.50');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');

            await expect(page.getByTestId('summary-row-gross-income')).toContainText('£20 an hour');
            await expect(page.getByTestId('summary-row-hours-worked')).toContainText('37.5');
            await expect(page.getByTestId('summary-row-days-worked')).toHaveCount(0);
            await expect(page.getByTestId('summary-row-state-pension')).toContainText('Yes');
        });

        await test.step('Switching Hourly to Daily evicts HoursWorked and requires /days before fast-forwarding', async () => {
            await page.getByTestId('change-gross-income').click();
            await page.getByTestId('amount').fill('400');
            await page.getByLabel('Daily').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');

            await page.getByTestId('days-worked').fill('4');
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/check-answers');

            await expect(page.getByTestId('summary-row-gross-income')).toContainText('£400 a day');
            await expect(page.getByTestId('summary-row-days-worked')).toContainText('4');
            await expect(page.getByTestId('summary-row-hours-worked')).toHaveCount(0);
        });
    });

    test('Start now link navigates to /salary and preserves an existing session', async ({page}) => {
        await test.step('Start now link points to /salary', async () => {
            await page.goto('/');
            const startLink = page.getByTestId('button-start-now');
            await expect(startLink).toHaveAttribute('href', '/salary');
            await startLink.click();
            await expect(page).toHaveURL('/salary');
        });

        await test.step('Returning to Start page and clicking Start now preserves existing answers', async () => {
            await page.getByTestId('amount').fill('450');
            await page.getByLabel('Daily').check();
            await page.getByTestId('button').click();
            await expect(page).toHaveURL('/days');

            await page.goto('/');
            await page.getByTestId('button-start-now').click();
            await expect(page).toHaveURL('/salary');
            await expect(page.getByTestId('amount')).toHaveValue('450');
            await expect(page.getByLabel('Daily')).toBeChecked();
        });
    });
});
