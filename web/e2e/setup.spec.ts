// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { setupCodeFromLog, signIn, superAdmin } from './superAdmin';

// Setup happens once per database, so this runs before every other test, in one browser
// (playwright.config.ts). A stack that is already set up, from an earlier run, is left as it is.
test('first-run setup creates the Super Admin with the code from the log', async ({
  page,
  request,
}) => {
  const status = (await (await request.get('/api/v1/system/status')).json()) as {
    setupRequired: boolean;
  };
  if (!status.setupRequired) {
    await expectTheAccountOfTheTestsToSignIn(page);
  }
  test.skip(!status.setupRequired, 'The stack has been set up by an earlier run.');

  await page.goto('/');
  await expect(page).toHaveURL(/\/setup$/);
  await expect(page.getByRole('heading', { name: 'Set up Flowe' })).toBeVisible();
  expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);

  await page.getByLabel('Setup code').fill(setupCodeFromLog());
  await page.getByLabel('Username').fill(superAdmin.username);
  await page.getByLabel('Display name').fill(superAdmin.displayName);
  await page.getByLabel('Password', { exact: true }).fill(superAdmin.password);
  // The strength meter appears once the estimate has loaded, and moves the button down: a click
  // made just before would land on the meter instead.
  await expect(page.getByRole('meter', { name: 'Password strength' })).toBeVisible();
  await page.getByRole('button', { name: 'Complete setup' }).click();

  const error = page.getByRole('alert');
  const signInPage = page.getByRole('heading', { name: 'Sign in' });
  await expect(error.or(signInPage)).toBeVisible();
  if (await error.isVisible()) {
    throw new Error(`Setup failed: "${(await error.textContent()) ?? ''}"`);
  }
  await expect(page.getByLabel('Username')).toHaveValue(superAdmin.username);
});

/**
 * A stack set up in any other way, such as by hand in a browser, has no account for the other
 * tests to sign in with. Every one of them would then time out waiting for the home page, so the
 * run stops here with the reason instead.
 */
async function expectTheAccountOfTheTestsToSignIn(page: Page) {
  await page.goto('/sign-in');
  await signIn(page);

  const error = page.getByRole('alert');
  const home = page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` });
  await expect(error.or(home)).toBeVisible();
  if (await error.isVisible()) {
    throw new Error(
      `The stack is already set up, but signing in as ${superAdmin.username} fails: ` +
        `"${(await error.textContent()) ?? ''}". A stack set up with another account, ` +
        'for example by hand in a browser, has no such account; run the tests against a new ' +
        'stack (CONTRIBUTING.md, End-to-end tests).',
    );
  }
}
