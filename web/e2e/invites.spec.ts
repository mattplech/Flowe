// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { signIn, superAdmin } from './superAdmin';

/** Signs in as the Super Admin and opens the admin area's Invites section from the user menu. */
async function openInvites(page: Page) {
  await page.goto('/sign-in');
  await signIn(page);
  await page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }).waitFor();
  await page.getByRole('button', { name: `Account of ${superAdmin.displayName}` }).click();
  await page.getByRole('menuitem', { name: 'Admin area' }).click();
  await expect(page.getByRole('heading', { name: 'Invites' })).toBeVisible();
}

/**
 * Waits until the dialog is fully shown, so axe sees its final colors. On touch devices React Aria
 * holds a new modal at opacity 0 for a few frames, before it sets data-entering, to see whether the
 * on-screen keyboard opens; only then does the dialog fade in. So the dialog and every ancestor
 * must be opaque and have no running animations.
 */
async function dialogSettled(page: Page) {
  await page.waitForFunction(() => {
    const dialog = document.querySelector('[role="dialog"]');
    for (let element = dialog; element !== null; element = element.parentElement) {
      if (getComputedStyle(element).opacity !== '1' || element.getAnimations().length > 0) {
        return false;
      }
    }
    return dialog !== null;
  });
}

/** Creates an invite link and returns it, as the Super Admin would copy it. */
async function createInviteLink(page: Page, expiry?: string): Promise<string> {
  // The button is in the section's header, and again in the empty state while there are no links.
  await page.getByRole('button', { name: 'Create invite link' }).first().click();
  const dialog = page.getByRole('dialog', { name: 'Create invite link' });
  if (expiry !== undefined) {
    await dialog.getByRole('button', { name: /Expires after/ }).click();
    await page.getByRole('option', { name: expiry }).click();
  }
  await dialog.getByRole('button', { name: 'Create link' }).click();
  // Signing in counts as confirming one's identity, so no password is asked for.
  const created = page.getByRole('dialog', { name: 'Invite link created' });
  const url = await created.getByRole('textbox', { name: 'Invite link' }).inputValue();
  expect(url).toMatch(/\/register#invite=[\w-]{43}$/);
  return url;
}

test('an invite link registers a new user, who then signs in', async ({
  page,
  browser,
}, testInfo) => {
  const consoleErrors = collectConsoleErrors(page);
  await openInvites(page);
  const url = await createInviteLink(page);
  await page.getByRole('button', { name: 'Done' }).click();

  // Every browser of the run registers its own user in the one database.
  const username = `e2e${testInfo.project.name.replace(/[^a-z]/gi, '')}${String(Date.now())}`;
  const visitor = await (await browser.newContext()).newPage();
  const visitorErrors = collectConsoleErrors(visitor);
  await visitor.goto(url);
  await expect(visitor.getByText('You’ve been invited to Flowe.', { exact: false })).toBeVisible();
  // The token stays in the address bar, so a reload keeps the invitation (ADR 0044). Firefox reports
  // a font download that a reload cancels as an error, so the reload waits for the fonts.
  await visitor.evaluate(() => document.fonts.ready);
  await visitor.reload();
  await expect(visitor.getByText('You’ve been invited to Flowe.', { exact: false })).toBeVisible();

  await visitor.getByLabel('Username').fill(username);
  await visitor.getByLabel('Display name').fill('Grace Hopper');
  await visitor.getByLabel('Password', { exact: true }).fill('compiler moth logbook');
  // The strength meter appears once the estimate has loaded, and moves the button down: a click
  // made just before would land on the meter instead.
  await expect(visitor.getByRole('meter', { name: 'Password strength' })).toBeVisible();
  await visitor.getByRole('button', { name: 'Create account' }).click();

  await expect(visitor.getByRole('heading', { name: 'Sign in' })).toBeVisible();
  await expect(visitor.getByLabel('Username')).toHaveValue(username);
  await visitor.getByLabel('Password', { exact: true }).fill('compiler moth logbook');
  await visitor.getByRole('button', { name: 'Sign in' }).click();
  await expect(visitor.getByRole('heading', { name: 'Welcome back, Grace Hopper.' })).toBeVisible();

  // The link worked once: opened again, it explains that registration is by invitation only.
  const second = await (await browser.newContext()).newPage();
  await second.goto(url);
  await expect(
    second.getByRole('heading', { name: 'Registration is by invitation only' }),
  ).toBeVisible();

  // The admin area lists it as used.
  await page.reload();
  await page.getByRole('radio', { name: /^Used · / }).click();
  await expect(page.getByText(`@${username}`)).toBeVisible();
  expect(consoleErrors).toEqual([]);
  expect(visitorErrors).toEqual([]);
});

test('the Invites section, its dialogs and registration have no accessibility violations', async ({
  page,
  browser,
}) => {
  // Firefox's page process crashes when Playwright and axe both compute the accessible name of an
  // element named by aria-labelledby, in either order, such as the section, a dialog or the expiry
  // select (see sign-in.spec.ts). So the section opens as a page of its own, and nothing on it is
  // found by its name: only by CSS and text, waiting with waitFor().
  await page.goto('/sign-in');
  await signIn(page);
  await page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }).waitFor();
  await page.goto('/admin/invites');
  await page.locator('main h2', { hasText: 'Invites' }).waitFor();
  expect((await new AxeBuilder({ page }).include('main').analyze()).violations).toEqual([]);

  await page.locator('main button', { hasText: 'Create invite link' }).first().click();
  const dialog = page.locator('[role="dialog"]');
  await dialog.waitFor();
  // On phones the dialog slides up and fades in; its colors are checked once it has.
  await dialogSettled(page);
  expect((await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations).toEqual(
    [],
  );

  await dialog.locator('button', { hasText: 'Create link' }).click();
  const link = dialog.locator('input[readonly]');
  await link.waitFor();
  await dialogSettled(page);
  expect((await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations).toEqual(
    [],
  );

  // The registration page, as the link opens it. waitFor() rather than a retried toBeVisible(),
  // and the scan is the last step on the page: either could crash Firefox (see smoke.spec.ts).
  const visitor = await (await browser.newContext()).newPage();
  await visitor.goto(await link.inputValue());
  await visitor.getByText('You’ve been invited to Flowe.', { exact: false }).waitFor();
  expect((await new AxeBuilder({ page: visitor }).analyze()).violations).toEqual([]);
});

test('an unused invite link can be revoked after confirmation', async ({
  page,
  browser,
}, testInfo) => {
  // Every browser of the run shares the database. One revokes, and picks its own link by its
  // expiry, so it never revokes a link another browser is about to register with.
  test.skip(testInfo.project.name !== 'chromium', 'Revoking runs in one browser.');
  await openInvites(page);
  const url = await createInviteLink(page, '30 days');
  await page.getByRole('button', { name: 'Done' }).click();

  // The newest link is listed first.
  const row = page.getByRole('row').filter({ hasText: 'in 30 days' }).first();
  await row.getByRole('button', { name: /^Revoke the link / }).click();
  const confirm = page.getByRole('dialog', { name: 'Revoke this invite link?' });
  await confirm.getByRole('button', { name: 'Revoke' }).click();
  await expect(confirm).toBeHidden();

  const visitor = await (await browser.newContext()).newPage();
  await visitor.goto(url);
  await expect(
    visitor.getByRole('heading', { name: 'Registration is by invitation only' }),
  ).toBeVisible();
});
