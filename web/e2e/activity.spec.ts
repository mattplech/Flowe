// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { dialogsSettled } from './dialogs';
import { signIn, superAdmin } from './superAdmin';

// Requirements §10.1: the project's activity log over the board, its filters, and a task's history.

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

/** Creates a task in To Do through its "New task", returning its task key. */
async function createTask(page: Page, title: string): Promise<string> {
  await page.getByRole('button', { name: 'New task in To Do' }).click();
  const dialog = page.getByRole('dialog', { name: 'New task in To Do' });
  await dialog.getByRole('textbox', { name: 'Title' }).fill(title);
  await page.getByRole('button', { name: 'Create' }).click();
  await expect(dialog).toBeHidden();
  const card = page.getByRole('button', { name: new RegExp(`-[0-9]+: ${title}$`) });
  await expect(card).toBeVisible();
  return ((await card.getAttribute('aria-label')) ?? '').split(':')[0] ?? '';
}

test('the activity log lists the changes, filters them and opens their tasks', async ({
  page,
}, testInfo) => {
  test.slow();
  const errors = collectConsoleErrors(page);
  const name = `Activity ${testInfo.project.name} ${String(Date.now())}`;
  await createProject(page, name);
  const taskKey = await createTask(page, 'Write the FAQ');

  await page.getByRole('button', { name: `Options for ${name}` }).click();
  await page.getByRole('menuitem', { name: 'Activity' }).click();
  await expect(page).toHaveURL(/\?activity$/);
  const log = page.getByRole('dialog', { name: 'Activity' });
  await expect(log.getByRole('heading', { name: 'Today' })).toBeVisible();
  await expect(log.getByText(`${superAdmin.displayName} created the project`)).toBeVisible();
  await expect(log.getByText(/created .* Write the FAQ in To Do/)).toBeVisible();
  // Not in Firefox, whose Playwright build crashes while axe scans a dialog over the board (see members.spec.ts).
  if (testInfo.project.name !== 'firefox') {
    await dialogsSettled(page);
    expect(
      (await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations,
    ).toEqual([]);
  }

  // A group without entries explains itself; "Clear filters" brings the entries back. On phones
  // the filters are in a sheet.
  const filtersButton = log.getByRole('button', { name: 'Filters' });
  const isPhone = await filtersButton.isVisible();
  if (isPhone) {
    await filtersButton.click();
    // The sheet must have settled before its select takes a press (React Aria on touch devices).
    await dialogsSettled(page);
    await page
      .getByRole('dialog', { name: 'Filters' })
      .getByRole('button', { name: /Action/ })
      .click();
  } else {
    await log.getByRole('button', { name: /Action/ }).click();
  }
  await page.getByRole('option', { name: 'Columns' }).click();
  if (isPhone) {
    await page
      .getByRole('dialog', { name: 'Filters' })
      .getByRole('button', { name: 'Close' })
      .click();
  }
  await expect(log.getByText('No activity matches these filters.')).toBeVisible();
  await log.getByRole('button', { name: 'Clear filters' }).click();
  await expect(log.getByRole('heading', { name: 'Today' })).toBeVisible();

  // The task key opens the task, whose history has its creation; Back returns to the log.
  await log.getByRole('link', { name: taskKey }).click();
  await expect(page).toHaveURL(new RegExp(`\\?task=${taskKey}$`));
  const task = page.getByRole('dialog', { name: new RegExp(`^Task ${taskKey}`) });
  await expect(task.getByRole('heading', { name: 'History · 1' })).toBeVisible();
  await expect(task.getByText(`${superAdmin.displayName} created the task in To Do`)).toBeVisible();
  await page.goBack();
  await expect(page.getByRole('dialog', { name: 'Activity' })).toBeVisible();
  expect(errors).toEqual([]);
});
