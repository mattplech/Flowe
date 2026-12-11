// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { dialogsSettled } from './dialogs';
import { signIn, superAdmin } from './superAdmin';

// Requirements §9.1: a save of an item someone else changed since it was loaded is refused, the
// other change is shown, and the user chooses between Reload and Overwrite.

/** Sends a request as the signed-in page, as someone else's change would arrive: without a version. */
async function send(page: Page, method: 'POST' | 'PATCH', path: string, body: object) {
  return page.evaluate(
    async ({ method, path, body }) => {
      const session = (await (await fetch('/api/v1/session')).json()) as { csrfToken: string };
      const response = await fetch(path, {
        method,
        headers: { 'Content-Type': 'application/json', 'X-CSRF-Token': session.csrfToken },
        body: JSON.stringify(body),
      });
      if (!response.ok) {
        throw new Error(`${path} failed with ${String(response.status)}.`);
      }
      return (await response.json()) as { key: string; id: string };
    },
    { method, path, body },
  );
}

test('someone else’s change is shown, and the user reloads it or overwrites it', async ({
  page,
}, testInfo) => {
  const errors = collectConsoleErrors(page);
  await page.goto('/sign-in');
  await signIn(page);
  await page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }).waitFor();
  const name = `Conflicts ${testInfo.project.name} ${String(Date.now())}`;
  const { key } = await send(page, 'POST', '/api/v1/projects', { name, color: 'teal' });
  const columnId = await page.evaluate(async (key) => {
    const board = (await (await fetch(`/api/v1/projects/${key}/board`)).json()) as {
      columns: { id: string; name: string }[];
    };
    return board.columns.find((column) => column.name === 'To Do')?.id ?? '';
  }, key);
  const task = await send(page, 'POST', `/api/v1/projects/${key}/tasks`, {
    columnId,
    title: 'Draft the launch post',
  });

  await page.goto(`/p/${key}?task=${task.key}`);
  const dialog = page.getByRole('dialog');
  await expect(dialog.getByRole('heading', { name: 'Draft the launch post' })).toBeVisible();

  // Overwrite: the user's title goes over the other change, which keeps the field the user didn't change.
  await page.getByRole('button', { name: 'Task options' }).click();
  await page.getByRole('menuitem', { name: 'Edit' }).click();
  await dialog.getByRole('textbox', { name: 'Title' }).fill('Draft the launch post, v2');
  await send(page, 'PATCH', `/api/v1/tasks/${task.key}`, { priority: 'critical' });
  await page.getByRole('button', { name: 'Save' }).click();

  const notice = dialog.getByRole('alert');
  await expect(notice).toContainText('Someone else changed this task in the meantime.');
  await expect(notice).toContainText('Critical');
  await expect(dialog.getByRole('textbox', { name: 'Title' })).toHaveValue(
    'Draft the launch post, v2',
  );
  await dialogsSettled(page);
  expect((await new AxeBuilder({ page }).include('[role="alert"]').analyze()).violations).toEqual(
    [],
  );
  await notice.getByRole('button', { name: 'Overwrite' }).click();
  await expect(dialog.getByRole('heading', { name: 'Draft the launch post, v2' })).toBeVisible();
  await expect(dialog.getByRole('img', { name: 'Critical priority' }).first()).toBeVisible();

  // A column renamed while someone else recolored it: Reload drops the new name and shows theirs.
  // Each browser of a run writes as the same user, so this test keeps to one conflict of each kind.
  await dialog.getByRole('button', { name: 'Close' }).click();
  await expect(dialog).toBeHidden();
  await page.getByRole('button', { name: 'Options for column To Do' }).click();
  await page.getByRole('menuitem', { name: 'Rename column' }).click();
  const field = page.getByRole('textbox', { name: 'Column name' });
  await field.fill('Backlog');
  await send(page, 'PATCH', `/api/v1/projects/${key}/columns/${columnId}`, { color: 'rose' });
  await field.press('Enter');

  const boardNotice = page.getByRole('alert');
  await expect(boardNotice).toContainText(
    'Someone else changed the column “To Do” in the meantime.',
  );
  await expect(boardNotice).toContainText('Rose');
  await boardNotice.getByRole('button', { name: 'Reload' }).click();
  await expect(boardNotice).toBeHidden();
  await expect(page.getByRole('region', { name: 'To Do', exact: true })).toBeVisible();
  await expect(page.getByRole('region', { name: 'Backlog', exact: true })).toBeHidden();

  // The refused saves are the 409s this test asks for, which browsers report as failed loads.
  expect(errors.filter((error) => !error.includes('409'))).toEqual([]);
});
