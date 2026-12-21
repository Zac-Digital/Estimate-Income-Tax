import {test, expect, Browser, Page, TestInfo} from '@playwright/test';
import AxeBuilder from '@axe-core/playwright';

async function performAccessibilityChecks(page: Page, testInfo: TestInfo) {
    const analysis = await new AxeBuilder({ page })
        .withTags(['wcag22aa', 'wcag21a', 'wcag21aa', 'wcag2a', 'wcag2aa', 'best-practice'])
        .analyze();

    await testInfo.attach('Accessibility', {
        body: JSON.stringify(analysis, null, 2),
        contentType: 'application/json'
    });

    expect(analysis.violations).toEqual([]);
}

async function performNoJsAccessibilityChecks(page: Page, browser: Browser, testInfo: TestInfo) {
    const url = page.url();
    const rawHtml = await page.content();
    const scriptFreeHtml = rawHtml.replace(/<script\b[^>]*>[\s\S]*?<\/script>/gi, '');

    // axe-core injects and runs JavaScript to audit the DOM, so we audit the script-stripped
    // HTML snapshot captured from the javaScriptEnabled: false test page.
    const auditContext = await browser.newContext({
        ignoreHTTPSErrors: true,
        javaScriptEnabled: true,
        viewport: page.viewportSize() ?? testInfo.project.use.viewport,
        userAgent: testInfo.project.use.userAgent,
        deviceScaleFactor: testInfo.project.use.deviceScaleFactor,
        isMobile: testInfo.project.use.isMobile,
        hasTouch: testInfo.project.use.hasTouch,
    });
    try {
        const auditPage = await auditContext.newPage();
        await auditPage.route(target => target.href === url, async route => {
            if (route.request().resourceType() === 'document') {
                await route.fulfill({
                    status: 200,
                    contentType: 'text/html; charset=utf-8',
                    body: scriptFreeHtml,
                });
                return;
            }
            await route.continue();
        });

        await auditPage.goto(url);
        await expect(auditPage.locator('body')).not.toHaveClass(/js-enabled/);
        await performAccessibilityChecks(auditPage, testInfo);
    } finally {
        await auditContext.close();
    }
}

test.describe('Accessibility', () => {
    test('Index Page', async ({page}, testInfo) => {
        await page.goto('/');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Salary Page', async ({page}, testInfo) => {
        await page.goto('/salary');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Salary Page (Validation Errors)', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('button').click();
        await expect(page.getByTestId('error-summary')).toBeVisible();
        await performAccessibilityChecks(page, testInfo);
    });

    test('Days Worked Page', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('128.32');
        await page.getByLabel('Daily').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/days');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Days Worked Page (Validation Error)', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('128.32');
        await page.getByLabel('Daily').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/days');
        await page.getByTestId('days-worked').fill('3.555');
        await page.getByTestId('button').click();
        await expect(page.getByTestId('error-summary')).toBeVisible();
        await performAccessibilityChecks(page, testInfo);
    });

    test('Hours Worked Page', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('16.8');
        await page.getByLabel('Hourly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/hours');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Hours Worked Page (Validation Error)', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('16.8');
        await page.getByLabel('Hourly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/hours');
        await page.getByTestId('hours-worked').fill('180');
        await page.getByTestId('button').click();
        await expect(page.getByTestId('error-summary')).toBeVisible();
        await performAccessibilityChecks(page, testInfo);
    });

    test('State Pension Page', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('32768.64');
        await page.getByLabel('Yearly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await performAccessibilityChecks(page, testInfo);
    });

    test('State Pension Page (Validation Error)', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('32768.64');
        await page.getByLabel('Yearly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await page.getByTestId('button').click();
        await expect(page.getByTestId('error-summary')).toBeVisible();
        await performAccessibilityChecks(page, testInfo);
    });

    test('Check Answers Page', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('32768.64');
        await page.getByLabel('Yearly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await page.getByLabel('No').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/check-answers');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Check Answers Page (Days Worked Row)', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('450');
        await page.getByLabel('Daily').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/days');
        await page.getByTestId('days-worked').fill('3.5');
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await page.getByLabel('Yes').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/check-answers');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Check Answers Page (Hours Worked Row)', async ({page}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('18.50');
        await page.getByLabel('Hourly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/hours');
        await page.getByTestId('hours-worked').fill('37.5');
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await page.getByLabel('No').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/check-answers');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Error 400 Page', async ({page}, testInfo) => {
        await page.goto('/error/400');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Error 404 Page', async ({page}, testInfo) => {
        await page.goto('/does-not-exist');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Error 405 Page', async ({page}, testInfo) => {
        await page.goto('/error/405');
        await performAccessibilityChecks(page, testInfo);
    });

    test('Error 500 Page', async ({page}, testInfo) => {
        await page.goto('/error/500');
        await performAccessibilityChecks(page, testInfo);
    });
});

test.describe('Accessibility (JavaScript disabled)', () => {
    test.use({ javaScriptEnabled: false });

    test('Index Page', async ({page, browser}, testInfo) => {
        await page.goto('/');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Salary Page', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Salary Page (Validation Errors)', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('button').click();
        await expect(page.getByTestId('error-summary')).toBeVisible();
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Days Worked Page', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('450');
        await page.getByLabel('Daily').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/days');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Days Worked Page (Validation Error)', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('450');
        await page.getByLabel('Daily').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/days');
        await page.getByTestId('button').click();
        await expect(page.getByTestId('error-summary')).toBeVisible();
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Hours Worked Page', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('18.50');
        await page.getByLabel('Hourly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/hours');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Hours Worked Page (Validation Error)', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('18.50');
        await page.getByLabel('Hourly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/hours');
        await page.getByTestId('button').click();
        await expect(page.getByTestId('error-summary')).toBeVisible();
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('State Pension Page', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('50000');
        await page.getByLabel('Yearly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('State Pension Page (Validation Error)', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('50000');
        await page.getByLabel('Yearly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await page.getByTestId('button').click();
        await expect(page.getByTestId('error-summary')).toBeVisible();
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Check Answers Page', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('50000');
        await page.getByLabel('Yearly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await page.getByLabel('No').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/check-answers');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Check Answers Page (Hours Worked Row)', async ({page, browser}, testInfo) => {
        await page.goto('/salary');
        await page.getByTestId('amount').fill('18.50');
        await page.getByLabel('Hourly').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/hours');
        await page.getByTestId('hours-worked').fill('37.5');
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/state-pension');
        await page.getByLabel('No').click();
        await page.getByTestId('button').click();
        await expect(page).toHaveURL('/check-answers');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Error 400 Page', async ({page, browser}, testInfo) => {
        await page.goto('/error/400');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Error 404 Page', async ({page, browser}, testInfo) => {
        await page.goto('/does-not-exist');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Error 405 Page', async ({page, browser}, testInfo) => {
        await page.goto('/error/405');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });

    test('Error 500 Page', async ({page, browser}, testInfo) => {
        await page.goto('/error/500');
        await performNoJsAccessibilityChecks(page, browser, testInfo);
    });
});
