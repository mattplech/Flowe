// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';
import { setupCodeFromLog, superAdmin } from './superAdmin';

// Setup happens once per database, so this runs before every other test, in one browser
// (playwright.config.ts). A stack that is already set up, from an earlier run, is left as it is.
test('first-run setup creates the Super Admin with the code from the log', async ({
  page,
  request,
}) => {
  const status = (await (await request.get('/api/v1/system/status')).json()) as {
    setupRequired: boolean;
  };
  test.skip(!status.setupRequired, 'The stack has been set up by an earlier run.');

  await page.goto('/');
  await expect(page).toHaveURL(/\/setup$/);
  await expect(page.getByRole('heading', { name: 'Set up Flowe' })).toBeVisible();
  expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);

  await page.getByLabel('Setup code').fill(setupCodeFromLog());
  await page.getByLabel('Username').fill(superAdmin.username);
  await page.getByLabel('Display name').fill(superAdmin.displayName);
  await page.getByLabel('Password').fill(superAdmin.password);
  await page.getByRole('button', { name: 'Complete setup' }).click();

  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible();
  await expect(page.getByLabel('Username')).toHaveValue(superAdmin.username);
});
