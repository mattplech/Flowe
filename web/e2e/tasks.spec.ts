// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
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
  // On phones the sheet's header has it, as "Create".
  await dialog.getByRole('button', { name: /^Create( project)?$/ }).click();
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
}

/** Creates a task in To Do through its "New task", returning its card. */
async function createTask(page: Page, title: string) {
  await page.getByRole('button', { name: 'New task in To Do' }).click();
  const dialog = page.getByRole('dialog', { name: 'New task in To Do' });
  await dialog.getByRole('textbox', { name: 'Title' }).fill(title);
  await page.getByRole('button', { name: 'Create' }).click();
  await expect(dialog).toBeHidden();
  const card = page.getByRole('button', { name: new RegExp(`-[0-9]+: ${title}$`) });
  await expect(card).toBeVisible();
  // The card's name follows the title, so later steps find it by its task key.
  const name = (await card.getAttribute('aria-label')) ?? '';
  return page.getByRole('button', { name: new RegExp(`^${name.split(':')[0] ?? ''}: `) });
}

async function taskOption(page: Page, item: string) {
  await page.getByRole('button', { name: 'Task options' }).click();
  await page.getByRole('menuitem', { name: item }).click();
}

test('tasks are created, opened by their address, edited with care and deleted', async ({
  page,
}, testInfo) => {
  // A long test, with two accessibility scans: desktop WebKit takes about 30 s for it, twice as
  // long as the other browsers. It stays one test, since each test would need a project of its own.
  test.slow();
  // One project per browser: every browser signs in as the same user, whose key checks are limited.
  await createProject(page, `Tasks ${testInfo.project.name} ${String(Date.now())}`);

  const card = await createTask(page, 'Write the FAQ');
  await expect(card).toContainText('Edited just now');

  await card.click();
  await expect(page).toHaveURL(/\?task=[A-Z0-9]+-1$/);
  const dialog = page.getByRole('dialog');
  await expect(dialog.getByRole('heading', { name: 'Write the FAQ' })).toBeVisible();
  expect((await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations).toEqual(
    [],
  );

  await taskOption(page, 'Edit');
  await dialog.getByRole('textbox', { name: 'Title' }).fill('Write the FAQ page');
  await page.getByRole('button', { name: 'Save' }).click();
  await expect(dialog.getByRole('heading', { name: 'Write the FAQ page' })).toBeVisible();

  // The open dialog is part of the address, so it survives a reload.
  await page.reload();
  await expect(dialog.getByRole('heading', { name: 'Write the FAQ page' })).toBeVisible();

  // Leaving the edit form with unsaved changes, here with the browser's back button, asks first.
  await taskOption(page, 'Edit');
  await dialog.getByRole('textbox', { name: 'Title' }).fill('Write the FAQ, edited');
  await page.goBack();
  await page.getByRole('button', { name: 'Keep editing' }).click();
  await expect(dialog.getByRole('textbox', { name: 'Title' })).toHaveValue('Write the FAQ, edited');
  await page.goBack();
  await page.getByRole('button', { name: 'Discard' }).click();
  await expect(page).not.toHaveURL(/\?task=/);
  await expect(card).toHaveAccessibleName(/-1: Write the FAQ page$/);

  // Deleting moves the task to the trash without asking; "Undo" restores it (requirements §8.11).
  await card.click();
  await taskOption(page, 'Delete task');
  await expect(page).not.toHaveURL(/\?task=/);
  await expect(page.getByRole('button', { name: /-1: Write the FAQ page$/ })).toBeHidden();
  await page.getByRole('region', { name: 'Undo' }).getByRole('button', { name: 'Undo' }).click();
  await expect(page.getByRole('button', { name: /-1: Write the FAQ page$/ })).toBeVisible();

  // Firefox's page process crashes when Playwright and axe both compute the accessible name of an
  // element named by aria-labelledby, such as the form's fields (see sign-in.spec.ts). So the edit
  // form of a new task is scanned last, found without asking for any of its fields by name.
  await (await createTask(page, 'Check the edit form')).click();
  await taskOption(page, 'Edit');
  await page.locator('[role="dialog"] textarea').waitFor();
  expect((await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations).toEqual(
    [],
  );
});
