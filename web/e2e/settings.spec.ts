// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Browser, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { registerUser, signInAs, type TestUser } from './users';

/** A 300 by 200 PNG, red on the left and blue on the right, drawn by the browser. */
async function pictureFrom(page: Page): Promise<Buffer> {
  const dataUrl = await page.evaluate(() => {
    const canvas = document.createElement('canvas');
    canvas.width = 300;
    canvas.height = 200;
    const context = canvas.getContext('2d');
    if (context === null) {
      throw new Error('No 2D canvas.');
    }
    context.fillStyle = '#e11d48';
    context.fillRect(0, 0, 150, 200);
    context.fillStyle = '#2563eb';
    context.fillRect(150, 0, 150, 200);
    return canvas.toDataURL('image/png');
  });
  return Buffer.from(dataUrl.split(',')[1] ?? '', 'base64');
}

// One user per browser for the whole file: the tests run in order and each puts back what it changed.
test.describe.configure({ mode: 'serial' });

let user: TestUser;
let opened: Page | undefined;

/** Signs the test's user in; the page's context closes after the test, so they don't pile up. */
async function signedIn(browser: Browser, baseURL: string | undefined): Promise<Page> {
  opened = await signInAs(browser, baseURL ?? '', user);
  return opened;
}

test.afterEach(async () => {
  await opened?.context().close();
  opened = undefined;
});

test.beforeAll(async ({ browser, baseURL }, testInfo) => {
  user = await registerUser(browser, baseURL ?? '', `settings${testInfo.project.name}`);
});

/*
 * Firefox's page process crashes when Playwright and axe both compute the accessible name of an
 * element named by aria-labelledby, such as the selects, the time zone field, the crop dialog and
 * its slider (see invites.spec.ts). So those are found by CSS and text, and the accessibility scans
 * have a test of their own, in which each section opens as a page of its own.
 */

test('the theme stays on this device and the date format follows the user', async ({
  browser,
  baseURL,
}) => {
  const page = await signedIn(browser, baseURL);
  const consoleErrors = collectConsoleErrors(page);
  await page.getByRole('button', { name: `Account of ${user.displayName}` }).click();
  await page.getByRole('menuitem', { name: 'Settings' }).click();
  await page.locator('main h2', { hasText: 'Profile' }).waitFor();

  await page.getByRole('link', { name: 'Appearance' }).click();
  await page.getByText('Dark', { exact: true }).click();
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
  await page.getByText('Compact', { exact: true }).click();
  await expect(page.locator('html')).toHaveAttribute('data-density', 'compact');

  await page.getByRole('link', { name: 'Regional' }).click();
  await page.locator('button', { hasText: 'Dec 8, 2026' }).click();
  await page.locator('[role="option"]', { hasText: '2026-12-08' }).click();
  // The page shows a choice at once, and saves the choices one after another: reloading before the
  // last one has been saved would cancel it.
  const clockSaved = page.waitForResponse(
    (response) =>
      response.url().endsWith('/api/v1/me/preferences') &&
      (response.request().postData() ?? '').includes('timeFormat'),
  );
  await page.getByText('12-hour', { exact: true }).click();
  await page.getByText('Tue, 2026-12-08, 2:30 PM').waitFor();
  expect((await clockSaved).ok()).toBe(true);

  await page.reload();
  await expect(page.locator('html')).toHaveAttribute('data-theme', 'dark');
  await page.getByText('Tue, 2026-12-08, 2:30 PM').waitFor();
  expect(consoleErrors).toEqual([]);

  // Another device: the regional settings came with the account, the appearance didn't.
  const other = await signInAs(browser, baseURL ?? '', user);
  try {
    await other.goto('/settings/regional');
    await other.getByText('Tue, 2026-12-08, 2:30 PM').waitFor();
    await expect(other.locator('html')).not.toHaveAttribute('data-theme');
    await expect(other.locator('html')).not.toHaveAttribute('data-density');
  } finally {
    await other.context().close();
  }
});

test('an avatar is cropped, shown in the header, and removed', async ({ browser, baseURL }) => {
  const page = await signedIn(browser, baseURL);
  const consoleErrors = collectConsoleErrors(page);
  await page.goto('/settings/profile');

  const chooser = page.waitForEvent('filechooser');
  await page.getByRole('button', { name: 'Upload image' }).click();
  await (
    await chooser
  ).setFiles({ name: 'halves.png', mimeType: 'image/png', buffer: await pictureFrom(page) });
  const dialog = page.locator('[role="dialog"]');
  await dialog.locator('input[type="range"]').waitFor();
  await dialog.locator('button', { hasText: 'Save avatar' }).click();

  await dialog.waitFor({ state: 'detached' });
  await page.getByRole('button', { name: 'Change avatar' }).waitFor();
  const headerAvatar = page.locator('header img[src^="/api/v1/files/"]');
  await expect(headerAvatar).toHaveAttribute('src', /^\/api\/v1\/files\/[0-9a-f-]{36}$/);
  await expect
    .poll(() => headerAvatar.evaluate((image: HTMLImageElement) => image.naturalWidth))
    .toBe(256);

  await page.getByRole('button', { name: 'Remove' }).click();
  await page.getByRole('button', { name: 'Upload image' }).waitFor();
  await expect(page.locator('header img[src^="/api/v1/files/"]')).toHaveCount(0);
  expect(consoleErrors).toEqual([]);
});

test('the display name is saved and shown in the user menu', async ({ browser, baseURL }) => {
  const page = await signedIn(browser, baseURL);
  await page.goto('/settings/profile');

  await page.getByLabel('Display name').fill('Mary Fairfax');
  await page.getByRole('button', { name: 'Save' }).click();

  await page.getByRole('button', { name: 'Account of Mary Fairfax' }).waitFor();
  await expect(page.getByLabel('Username')).not.toBeEditable();

  // Back to the name the other tests sign in with.
  await page.getByLabel('Display name').fill(user.displayName);
  await page.getByRole('button', { name: 'Save' }).click();
  await page.getByRole('button', { name: `Account of ${user.displayName}` }).waitFor();
});

test('the settings sections have no accessibility violations', async ({ browser, baseURL }) => {
  const page = await signedIn(browser, baseURL);
  for (const [path, heading] of [
    ['/settings/profile', 'Profile'],
    ['/settings/appearance', 'Appearance'],
    ['/settings/regional', 'Regional'],
  ] as const) {
    await page.goto(path);
    await page.locator('main h2', { hasText: heading }).waitFor();
    expect((await new AxeBuilder({ page }).include('main').analyze()).violations).toEqual([]);
  }
});
