// SPDX-License-Identifier: AGPL-3.0-or-later

import { execFileSync } from 'node:child_process';
import { fileURLToPath } from 'node:url';
import type { Page } from '@playwright/test';

/** The account the setup test creates and the other tests sign in with. */
export const superAdmin = {
  username: 'e2eadmin',
  displayName: 'Ada Lovelace',
  password: 'analytical engine notes',
};

/** Signs in with that account, on the sign-in page the browser shows. */
export async function signIn(page: Page) {
  await page.getByLabel('Username').fill(superAdmin.username);
  await page.getByLabel('Password', { exact: true }).fill(superAdmin.password);
  await page.getByRole('button', { name: 'Sign in' }).click();
}

const repositoryRoot = fileURLToPath(new URL('../..', import.meta.url));

/**
 * The newest setup code in the app's log, as an operator would read it (requirements §6.2). The
 * log is JSON, Compose's default format, one entry per line; the setup entry carries the code as a
 * property.
 */
export function setupCodeFromLog(): string {
  const log = execFileSync('docker', ['compose', 'logs', 'flowe', '--no-log-prefix'], {
    cwd: repositoryRoot,
    encoding: 'utf8',
  });
  const codes = log
    .split('\n')
    .filter((line) => line.includes('"SetupCode"'))
    .map((line) => (JSON.parse(line) as { SetupCode: string }).SetupCode);
  const code = codes.at(-1);
  if (code === undefined) {
    throw new Error('The app logged no setup code. Is the Compose stack running?');
  }
  return code;
}
