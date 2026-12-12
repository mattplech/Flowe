// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { dialogsSettled } from './dialogs';
import { registerUser, signInAs } from './users';

// Requirements §8.8: deleted tasks and columns go to the trash, whose view shows them, restores
// them and deletes them permanently.

/** Creates a task in a column through its "New task". */
async function createTask(page: Page, column: string, title: string) {
  await page.getByRole('button', { name: `New task in ${column}` }).click();
  const dialog = page.getByRole('dialog', { name: `New task in ${column}` });
  await dialog.getByRole('textbox', { name: 'Title' }).fill(title);
  await page.getByRole('button', { name: 'Create' }).click();
  await expect(dialog).toBeHidden();
  await expect(page.getByRole('button', { name: new RegExp(`-[0-9]+: ${title}$`) })).toBeVisible();
}

test('deleted tasks and columns are restored from the trash or deleted permanently', async ({
  browser,
  baseURL,
}, testInfo) => {
  test.slow();
  // A user of its own, so its project key checks don't add to the shared Super Admin's.
  const user = await registerUser(browser, baseURL ?? '', 'trash');
  const page = await signInAs(browser, baseURL ?? '', user);
  const errors = collectConsoleErrors(page);
  const name = `Trash ${testInfo.project.name} ${String(Date.now())}`;

  await page.getByRole('button', { name: 'New project' }).click();
  const creation = page.getByRole('dialog', { name: 'New project' });
  await creation.getByRole('textbox', { name: 'Name' }).fill(name);
  await expect(creation.getByText('Available')).toBeVisible();
  await creation.getByRole('button', { name: /^Create( project)?$/ }).click();
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();

  // A task deleted on its own, and a column with a task of its own, which asks first.
  await createTask(page, 'To Do', 'Old blog theme');
  await page.getByRole('button', { name: /-1: Old blog theme$/ }).click();
  await page.getByRole('button', { name: 'Task options' }).click();
  await page.getByRole('menuitem', { name: 'Delete task' }).click();
  await expect(page.getByRole('button', { name: /-1: Old blog theme$/ })).toBeHidden();

  await createTask(page, 'In Progress', 'Hero illustration');
  await page.getByRole('button', { name: 'Options for column In Progress' }).click();
  await page.getByRole('menuitem', { name: 'Delete column' }).click();
  const confirm = page.getByRole('dialog', { name: 'Delete column?' });
  await expect(confirm).toContainText('go to the trash');
  await confirm.getByRole('button', { name: 'Delete column' }).click();
  await expect(page.getByRole('region', { name: 'In Progress' })).toBeHidden();

  await page.getByRole('button', { name: 'Trash', exact: true }).click();
  await expect(page.getByRole('heading', { level: 1, name: 'Trash' })).toBeVisible();
  await expect(page.getByText('2 tasks · 1 column · 0 tags')).toBeVisible();
  const deletedColumn = page.getByRole('region', { name: 'In Progress, deleted' });
  await expect(deletedColumn).toContainText('Deleted');
  await expect(deletedColumn).toContainText('With the column');
  expect((await new AxeBuilder({ page }).analyze()).violations).toEqual([]);

  // The task deleted on its own goes back to its column.
  await page.getByRole('button', { name: /^Restore [A-Z0-9]+-1$/ }).click();
  await expect(page.getByText('1 task · 1 column · 0 tags')).toBeVisible();

  await page.getByRole('button', { name: 'Empty trash' }).click();
  const emptying = page.getByRole('dialog', { name: 'Empty the trash?' });
  // Playwright's Firefox crashes while axe scans a dialog labelled by its heading (see
  // members.spec.ts), so the confirmation is scanned in the other browsers.
  if (testInfo.project.name !== 'firefox') {
    await dialogsSettled(page);
    expect(
      (await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations,
    ).toEqual([]);
  }
  await emptying.getByRole('button', { name: 'Empty trash' }).click();
  await expect(page.getByText('The trash is empty')).toBeVisible();
  await expect(page.getByRole('button', { name: 'Empty trash' })).toBeDisabled();

  await page.getByRole('button', { name: 'Back to board' }).click();
  await expect(page.getByRole('button', { name: /-1: Old blog theme$/ })).toBeVisible();
  await expect(page.getByRole('region', { name: 'In Progress' })).toBeHidden();
  expect(errors).toEqual([]);
});
