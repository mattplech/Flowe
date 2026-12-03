// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';
import { signIn, superAdmin } from './superAdmin';

const welcome = `Welcome back, ${superAdmin.displayName}.`;

test('a visitor signs in, lands on the page they asked for, and signs out', async ({ page }) => {
  // The browser reports every Content Security Policy violation on the console; there must be
  // none, from the app, its font or its components (architecture: Risks).
  const consoleErrors: string[] = [];
  page.on('console', (message) => {
    if (message.type() === 'error') {
      consoleErrors.push(message.text());
    }
  });

  await page.goto('/');
  await expect(page).toHaveURL(/\/sign-in\?returnUrl=/);
  await signIn(page);

  await expect(page.getByRole('heading', { name: welcome })).toBeVisible();
  await expect(page).toHaveURL(/\/$/);

  await page.getByRole('button', { name: `Account of ${superAdmin.displayName}` }).click();
  await expect(page.getByRole('menuitem', { name: 'Source code' })).toHaveAttribute(
    'href',
    /^https:\/\/github\.com\/mattplech\/Flowe\/tree\//,
  );
  await page.getByRole('menuitem', { name: 'Sign out' }).click();

  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible();
  await page.goto('/');
  await expect(page).toHaveURL(/\/sign-in/);
  expect(consoleErrors.filter((error) => !error.includes('401'))).toEqual([]);
});

test('the home page has no accessibility violations', async ({ page }) => {
  await page.goto('/sign-in');
  await signIn(page);
  // Firefox's page process crashes when Playwright and axe both compute the accessible name of an
  // element named by aria-labelledby, in either order: here the sort select's button. So the scan
  // is the last step on the page, and it waits with waitFor(): a retried toBeVisible() computes
  // more names than the heading's, and sometimes crashed the scan after it.
  await page.getByRole('heading', { name: welcome }).waitFor();

  expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);
});

test('a wrong password shows the generic error', async ({ page }) => {
  await page.goto('/sign-in');

  await page.getByLabel('Username').fill(superAdmin.username);
  await page.getByLabel('Password', { exact: true }).fill('not the password at all');
  await page.getByRole('button', { name: 'Sign in' }).click();

  await expect(page.getByRole('alert')).toHaveText('The username or password is wrong.');
});
