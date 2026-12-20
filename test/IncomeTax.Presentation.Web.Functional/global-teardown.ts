import {execFileSync} from 'node:child_process';
import fs from 'node:fs';
import path from 'node:path';
import {COMPOSE_FILE, COMPOSE_PROJECT_NAME, COMPOSE_SUBNET_PREFIX, INGRESS_PORT} from './playwright.config';

const DOCKER_BINARY_NAME = process.platform === 'win32' ? 'docker.exe' : 'docker';
const TRUSTED_DOCKER_DIRS = process.platform === 'win32'
    ? ['C:\\Program Files\\Docker\\Docker\\resources\\bin']
    : [
        '/usr/bin',
        '/usr/local/bin',
        '/opt/homebrew/bin',
        '/Applications/Docker.app/Contents/Resources/bin',
        '/Applications/Rancher Desktop.app/Contents/Resources/resources/darwin/bin',
    ];

function resolveDockerBinary(): string {
    const pathDirs = (process.env.PATH ?? '')
        .split(path.delimiter)
        .filter((dir) => path.isAbsolute(dir));

    for (const dir of [...TRUSTED_DOCKER_DIRS, ...pathDirs]) {
        const candidate = path.join(dir, DOCKER_BINARY_NAME);
        if (fs.existsSync(candidate)) {
            return candidate;
        }
    }

    throw new Error('Unable to locate the Docker executable in any absolute directory.');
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
