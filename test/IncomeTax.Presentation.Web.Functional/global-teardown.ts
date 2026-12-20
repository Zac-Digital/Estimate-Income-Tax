import {execFileSync} from 'node:child_process';
import {COMPOSE_FILE, COMPOSE_PROJECT_NAME, INGRESS_PORT} from './playwright.config';

export default function globalTeardown(): void {
    execFileSync(
        'docker',
        ['compose', '-p', COMPOSE_PROJECT_NAME, '-f', COMPOSE_FILE, 'down', '--remove-orphans', '--rmi', 'local'],
        {
            env: {
                ...process.env,
                INGRESS_PORT,
            },
            stdio: 'inherit',
        },
    );
}
