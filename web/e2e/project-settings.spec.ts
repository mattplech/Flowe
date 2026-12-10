// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { signIn, superAdmin } from './superAdmin';

/** Creates a project through the dialog, which opens its board. */
async function createProject(page: Page, name: string) {
  await page.goto('/sign-in');
  await signIn(page);
  await page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }).waitFor();
  await page.getByRole('button', { name: 'New project' }).click();
  const dialog = page.getByRole('dialog', { name: 'New project' });
  await dialog.getByRole('textbox', { name: 'Name' }).fill(name);
  await expect(dialog.getByText('Available')).toBeVisible();
  await dialog.getByRole('button', { name: /^Create( project)?$/ }).click();
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
}

/**
 * Scans the open dialogs for accessibility violations, once they have stopped animating. Not in
 * Firefox, whose Playwright build crashes while axe scans a dialog over the board (see members.spec.ts).
 */
async function expectAccessibleDialogs(page: Page, project: string) {
  if (project === 'firefox') {
    return;
  }
  await page.waitForFunction(() =>
    Array.from(document.querySelectorAll('[role="dialog"]')).every(
      (dialog: Element) => dialog.getAnimations({ subtree: true }).length === 0,
    ),
  );
  expect((await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations).toEqual(
    [],
  );
}

test('Project details, the settings and deleting a project', async ({ page }, testInfo) => {
  test.slow();
  const consoleErrors = collectConsoleErrors(page);
  const name = `Settings ${testInfo.project.name} ${String(Date.now())}`;
  await createProject(page, name);

  // The project's name opens Project details, at ?details (requirements §7.1, §8.1).
  await page.getByRole('button', { name: `Project details, ${name}` }).click();
  const details = page.getByRole('dialog', { name });
  await expect(details.getByText('No description yet.')).toBeVisible();
  await expect(details.getByText('1 member')).toBeVisible();
  await expect(page).toHaveURL(/\?details$/);
  await expectAccessibleDialogs(page, testInfo.project.name);

  // Its "Project settings" opens the settings, at ?settings.
  await details.getByRole('button', { name: 'Project settings' }).click();
  const settings = page.getByRole('dialog', { name: 'Project settings' });
  await expect(page).toHaveURL(/\?settings$/);
  const renamed = `${name} renamed`;
  await settings.getByRole('textbox', { name: 'Name' }).fill(renamed);
  await expect(settings.getByText('Unsaved changes')).toBeVisible();
  await expectAccessibleDialogs(page, testInfo.project.name);
  // Saving closes the settings and returns to Project details, which show the change.
  await settings.getByRole('button', { name: 'Save changes' }).click();
  await expect(settings).toBeHidden();
  await expect(page.getByRole('dialog', { name: renamed })).toBeVisible();
  await expect(page).toHaveURL(/\?details$/);
  await expect(page.getByRole('heading', { level: 1, name: renamed })).toBeVisible();
  await page
    .getByRole('dialog', { name: renamed })
    .getByRole('button', { name: 'Project settings' })
    .click();

  // Deleting asks for the project's name, then returns to the home page without the project.
  await settings.getByRole('tab', { name: 'Danger zone' }).click();
  await settings.getByRole('button', { name: 'Delete project' }).click();
  const confirm = page.getByRole('dialog', { name: `Delete ${renamed}?` });
  await confirm.getByRole('textbox', { name: `Type ${renamed} to confirm` }).fill(renamed);
  await expectAccessibleDialogs(page, testInfo.project.name);
  await confirm.getByRole('button', { name: 'Delete project' }).click();
  await expect(
    page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }),
  ).toBeVisible();
  await expect(page.getByText(renamed)).toBeHidden();

  expect(consoleErrors).toEqual([]);
});
