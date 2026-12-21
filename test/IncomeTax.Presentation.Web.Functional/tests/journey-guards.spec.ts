import {test, expect} from '@playwright/test';

const SERVICE_NAME = 'Estimate Income Tax';

test.describe('Journey Guards and Error Pages', () => {
    for (const path of ['/days', '/hours', '/state-pension', '/check-answers']) {
        test(`GET and HEAD requests to ${path} without session redirect to /salary`, async ({request}) => {
            const getResponse = await request.get(path, { maxRedirects: 0 });
            expect(getResponse.status()).toBe(302);
            expect(getResponse.headers()['location']).toBe('/salary');

            const headResponse = await request.head(path, { maxRedirects: 0 });
            expect(headResponse.status()).toBe(302);
            expect(headResponse.headers()['location']).toBe('/salary');
        });
    }

    for (const path of ['/salary', '/days', '/hours', '/state-pension']) {
        for (const method of ['OPTIONS', 'PUT', 'DELETE', 'PATCH']) {
            test(`${method} request to ${path} returns branded 405 Method Not Allowed`, async ({request}) => {
                const response = await request.fetch(path, { method, maxRedirects: 0 });
                expect(response.status()).toBe(405);
                expect(response.headers()['allow']).toBe('GET, HEAD, POST');
                const body = await response.text();
                expect(body).toContain('There is a problem');
                expect(body).toContain('This page does not support the request method that was used.');
            });
        }
    }

    for (const path of ['/', '/check-answers']) {
        for (const method of ['POST', 'OPTIONS', 'PUT', 'DELETE', 'PATCH']) {
            test(`${method} request to ${path} returns branded 405 Method Not Allowed`, async ({request}) => {
                const response = await request.fetch(path, { method, maxRedirects: 0 });
                expect(response.status()).toBe(405);
                expect(response.headers()['allow']).toBe('GET, HEAD');
                const body = await response.text();
                expect(body).toContain('There is a problem');
                expect(body).toContain('This page does not support the request method that was used.');
            });
        }
    }

    test('Unknown route renders branded GOV.UK 404 page without journey redirect', async ({page}) => {
        const response = await page.goto('/does-not-exist');
        expect(response?.status()).toBe(404);
        await expect(page).toHaveTitle(`Page not found - ${SERVICE_NAME} - GOV.UK`);
        await expect(page.getByRole('heading', { level: 1, name: 'Page not found' })).toBeVisible();
        await expect(page.getByTestId('service-navigation')).toBeVisible();
        await expect(page.getByTestId('back-link')).toHaveCount(0);
        await expect(page.getByRole('link', { name: 'start again to estimate your Income Tax' })).toHaveAttribute('href', '/');
    });

    test('POST without antiforgery token renders branded GOV.UK 400 page', async ({request}) => {
        const response = await request.post('/salary', {
            form: { Amount: '50000', Period: 'Year' },
            maxRedirects: 0,
        });
        expect(response.status()).toBe(400);
        const body = await response.text();
        expect(body).toContain(`<title>There is a problem - ${SERVICE_NAME} - GOV.UK</title>`);
        expect(body).toContain('We could not process your request.');
        expect(body).toContain('start again to estimate your Income Tax');
    });

    test('500 error page renders branded GOV.UK problem copy without back link', async ({page}) => {
        const response = await page.goto('/error/500');
        expect(response?.status()).toBe(500);
        await expect(page).toHaveTitle(`Sorry, there is a problem with the service - ${SERVICE_NAME} - GOV.UK`);
        await expect(page.getByRole('heading', { level: 1, name: 'Sorry, there is a problem with the service' })).toBeVisible();
        await expect(page.getByText('We have not saved your answers.')).toBeVisible();
        await expect(page.getByTestId('back-link')).toHaveCount(0);
        await expect(page.getByRole('link', { name: 'return to the start page' })).toHaveAttribute('href', '/');
    });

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

    test('Start link, Check Answers cleanup, route guards, period switching, and Change fast-forward work end to end', async ({page}) => {
        await test.step('Start page uses anchor link with no form', async () => {
            await page.goto('/');
            await expect(page.locator('form')).toHaveCount(0);
            const startLink = page.getByTestId('button-start-now');
            await expect(startLink).toHaveAttribute('href', '/salary');
            await startLink.click();
            await expect(page).toHaveURL('/salary');
        });

        await test.step('Complete Daily journey and enforce optional route guards', async () => {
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

        await test.step('Check Answers has no form, no dead links, and default optional rows', async () => {
            await expect(page.locator('form')).toHaveCount(0);
            await expect(page.locator('a[href="#"]')).toHaveCount(0);
            await expect(page.getByText('These optional details currently use default values.')).toBeVisible();

            for (const rowTestId of [
                'summary-row-tax-code',
                'summary-row-scottish-income-tax',
                'summary-row-pension-contributions',
                'summary-row-student-loan',
                'summary-row-postgraduate-loan',
            ]) {
                await expect(page.getByTestId(rowTestId)).toHaveClass(/govuk-summary-list__row--no-actions/);
            }
        });

        await test.step('Returning to Start page and clicking Start now preserves existing session', async () => {
            await page.goto('/');
            await page.getByTestId('button-start-now').click();
            await expect(page).toHaveURL('/salary');
            await expect(page.getByTestId('amount')).toHaveValue('450');
            await expect(page.getByLabel('Daily')).toBeChecked();
        });

        await test.step('Switching Daily to Yearly evicts DaysWorked and fast-forwards to Check Answers', async () => {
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
});
