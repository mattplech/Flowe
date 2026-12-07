// SPDX-License-Identifier: AGPL-3.0-or-later

import { existsSync, readFileSync } from 'node:fs';
import { parseEnv } from 'node:util';
import { defineConfig, devices } from '@playwright/test';

/**
 * End-to-end tests against the Compose stack built from source (ADR 0024), on desktop browsers,
 * phone sizes and both color schemes. Start the stack first: `docker compose up -d --build --wait`.
 * The tests open the app at its public URL, with the same default as docker-compose.yml: the app
 * answers only at that URL's host name (ADR 0040), and its CSRF check refuses changes from any
 * other origin, a different port included (ADR 0010).
 */
const publicUrl =
  composeSetting('FLOWE_PUBLIC_BASE_URL') ??
  `http://localhost:${composeSetting('FLOWE_HTTP_PORT') ?? '8080'}`;

/**
 * A setting as Compose resolves it: the environment first, then the `.env` file in the repository
 * root, so the tests reach the stack however it was set up.
 */
function composeSetting(name: string): string | undefined {
  const fromEnvironment = process.env[name];
  if (fromEnvironment !== undefined && fromEnvironment !== '') {
    return fromEnvironment;
  }
  const envFile = new URL('../.env', import.meta.url);
  if (!existsSync(envFile)) {
    return undefined;
  }
  const value = parseEnv(readFileSync(envFile, 'utf8'))[name];
  return value === '' ? undefined : value;
}

// First-run setup can happen once per database, so it runs first, in one browser; every other
// project signs in with the account it creates.
const afterSetup = { dependencies: ['setup'], testIgnore: /setup\.spec\.ts/ };

export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  forbidOnly: process.env.CI !== undefined,
  retries: process.env.CI === undefined ? 0 : 1,
  reporter: process.env.CI === undefined ? 'list' : [['github'], ['html', { open: 'never' }]],
  use: {
    baseURL: publicUrl,
    trace: 'retain-on-failure',
  },
  projects: [
    { name: 'setup', testMatch: /setup\.spec\.ts/, use: { ...devices['Desktop Chrome'] } },
    { name: 'chromium', use: { ...devices['Desktop Chrome'] }, ...afterSetup },
    {
      name: 'chromium-dark',
      use: { ...devices['Desktop Chrome'], colorScheme: 'dark' },
      ...afterSetup,
    },
    { name: 'firefox', use: { ...devices['Desktop Firefox'] }, ...afterSetup },
    { name: 'webkit', use: { ...devices['Desktop Safari'] }, ...afterSetup },
    { name: 'phone-android', use: { ...devices['Pixel 7'] }, ...afterSetup },
    { name: 'phone-ios', use: { ...devices['iPhone 15'] }, ...afterSetup },
  ],
});
