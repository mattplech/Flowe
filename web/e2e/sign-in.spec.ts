// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { superAdmin } from './superAdmin';

async function signIn(page: Page) {
  await page.getByLabel('Username').fill(superAdmin.username);
  await page.getByLabel('Password').fill(superAdmin.password);
  await page.getByRole('button', { name: 'Sign in' }).click();
}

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

  // waitFor() rather than toBeVisible(): Firefox's page process can crash during the
  // accessibility scan below if a retried toBeVisible() came first.
  await page.getByRole('heading', { name: `Welcome, ${superAdmin.displayName}` }).waitFor();
  await expect(page).toHaveURL(/\/$/);
  expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);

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

test('a wrong password shows the generic error', async ({ page }) => {
  await page.goto('/sign-in');

  await page.getByLabel('Username').fill(superAdmin.username);
  await page.getByLabel('Password').fill('not the password at all');
  await page.getByRole('button', { name: 'Sign in' }).click();

  await expect(page.getByRole('alert')).toHaveText('The username or password is wrong.');
});
