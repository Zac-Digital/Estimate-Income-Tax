import crypto from 'node:crypto';
import path from 'node:path';
import {defineConfig, devices} from '@playwright/test';

// Hash the checkout path so parallel clones/worktrees get a distinct Compose project name and host port (18000-47999).
// Playwright loads this file synchronously before webServer starts and again in each worker, so the values must be deterministic.
const REPO_ROOT = path.resolve(__dirname, '../..');
const CHECKOUT_HASH = crypto.createHash('sha256').update(REPO_ROOT).digest();
const DEFAULT_INGRESS_PORT = 18000 + (CHECKOUT_HASH.readUInt16BE(0) % 30000);
const SUBNET_INDEX = CHECKOUT_HASH.readUInt16BE(2) % 4096;
const DEFAULT_INGRESS_SUBNET = `172.30.${Math.floor(SUBNET_INDEX / 16)}.${(SUBNET_INDEX % 16) * 16}/28`;

// Exported so global-teardown.ts tears down the exact same Compose stack; env vars allow explicit overrides.
export const INGRESS_PORT = process.env.INGRESS_PORT ?? String(DEFAULT_INGRESS_PORT);
export const INGRESS_SUBNET = process.env.INGRESS_SUBNET ?? DEFAULT_INGRESS_SUBNET;
export const COMPOSE_PROJECT_NAME =
    process.env.COMPOSE_PROJECT_NAME ?? `estimate-income-tax-${CHECKOUT_HASH.subarray(0, 4).toString('hex')}`;
export const COMPOSE_FILE = path.resolve(REPO_ROOT, 'compose.yaml');

const BASE_URL = `https://localhost:${INGRESS_PORT}`;

export default defineConfig({
    testDir: './tests',
    fullyParallel: true,
    workers: '100%',
    forbidOnly: !!process.env.CI,
    retries: process.env.CI
        ? [
            { count: 1 },
            { count: 2, condition: /Target crashed|worker process exited unexpectedly/ },
        ]
        : 0,
    retryStrategy: 'deferred',
    globalTeardown: './global-teardown.ts',
    reporter: [
        ['html', { open: 'never' }],
        ...(process.env.CI
            ? [['failures'] as const, ['github'] as const]
            : [['list'] as const]),
    ],

    use: {
        baseURL: BASE_URL,
        ignoreHTTPSErrors: true,
        locateOnlyVisible: true,

        screenshot: 'only-on-failure',
        video: 'on-first-retry',
        trace: 'on-first-retry'
    },

    webServer: {
        command: `docker compose -p "${COMPOSE_PROJECT_NAME}" -f "${COMPOSE_FILE}" up --build`,
        env: {
            INGRESS_PORT,
            INGRESS_SUBNET,
            HSTS_INCLUDE_LOOPBACK: 'true',
        },
        gracefulShutdown: {
            signal: 'SIGTERM',
            timeout: 10_000,
        },
        ignoreHTTPSErrors: true,
        // Always build and test this checkout's own stack rather than reusing a container from another branch.
        reuseExistingServer: false,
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
