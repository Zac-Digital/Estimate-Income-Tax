import path from 'node:path';
import {defineConfig, devices} from '@playwright/test';

const BASE_URL = 'https://localhost:8443';
const COMPOSE_FILE = path.resolve(__dirname, '../../compose.yaml');

export default defineConfig({
    testDir: './tests',
    fullyParallel: true,
    workers: '100%',
    forbidOnly: !!process.env.CI,
    retries: process.env.CI ? 1 : 0,
    reporter: [
        ['html', { open: 'never' }],
        ['list'],
        ...(process.env.CI ? [['github'] as const] : []),
    ],

    use: {
        baseURL: BASE_URL,
        ignoreHTTPSErrors: true,

        screenshot: 'only-on-failure',
        video: 'on-first-retry',
        trace: 'on-first-retry'
    },

    webServer: {
        command: `docker compose -f "${COMPOSE_FILE}" up --build`,
        ignoreHTTPSErrors: true,
        reuseExistingServer: !process.env.CI,
        stdout: 'pipe',
        stderr: 'pipe',
        timeout: 180_000,
        url: BASE_URL,
    },

    projects: [
        {
            name: 'Google Chrome',
            use: {...devices['Desktop Chrome']},
        },
        {
            name: 'Microsoft Edge',
            use: {...devices['Desktop Edge']},
        },
        {
            name: 'Mozilla Firefox',
            use: {...devices['Desktop Firefox']},
        },
        {
            name: 'Apple Safari',
            use: {...devices['Desktop Safari']},
        },
        {
            name: 'Android Phone',
            use: {...devices['Pixel 7']},
        },
        {
            name: 'iOS',
            use: {...devices['iPhone 15']},
        },
        {
            name: 'Android Tablet',
            use: {...devices['Galaxy Tab S9']},
        },
        {
            name: 'iPadOS',
            use: {...devices['iPad (gen 11)']},
        },
    ],
});
