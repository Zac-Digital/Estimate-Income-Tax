import {execFileSync} from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import {COMPOSE_FILE, COMPOSE_PROJECT_NAME, COMPOSE_SUBNET_PREFIX, INGRESS_PORT} from './playwright.config';

const DOCKER_BINARY_NAME = process.platform === 'win32' ? 'docker.exe' : 'docker';

function isExecutableFile(filePath: string): boolean {
    try {
        if (!fs.statSync(filePath).isFile()) {
            return false;
        }
        fs.accessSync(filePath, fs.constants.X_OK);
        return true;
    } catch {
        return false;
    }
}

// Resolves Docker to an absolute path so execFileSync does not trigger SonarCloud rule typescript:S4036.
function resolveDockerBinary(): string {
    const pathEntries = (process.env.PATH ?? '').split(path.delimiter);

    for (const rawEntry of pathEntries) {
        const entry = rawEntry.trim();
        const dir = entry.startsWith('"') && entry.endsWith('"') ? entry.slice(1, -1) : entry;
        if (!path.isAbsolute(dir)) {
            continue;
        }

        const candidate = path.join(dir, DOCKER_BINARY_NAME);
        if (isExecutableFile(candidate)) {
            return candidate;
        }
    }

    throw new Error('Docker is not available on PATH.');
}

export default function globalTeardown(): void {
    execFileSync(
        resolveDockerBinary(),
        ['compose', '-p', COMPOSE_PROJECT_NAME, '-f', COMPOSE_FILE, 'down', '--remove-orphans', '--rmi', 'local'],
        {
            env: {
                ...process.env,
                INGRESS_PORT,
                COMPOSE_SUBNET_PREFIX,
            },
            stdio: 'inherit',
        },
    );
}
