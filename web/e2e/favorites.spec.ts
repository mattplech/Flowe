// SPDX-License-Identifier: AGPL-3.0-or-later

import { expect, test } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { signIn, superAdmin } from './superAdmin';

// Requirements §13.2 and §13.8: favorites and the recently opened projects of the home page.

test('a project starred on its board is a favorite and recently opened', async ({
  page,
}, testInfo) => {
  const errors = collectConsoleErrors(page);
  const name = `Starred ${testInfo.project.name} ${String(Date.now())}`;
  await page.goto('/sign-in');
  await signIn(page);
  await page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }).waitFor();
  await page.getByRole('button', { name: 'New project' }).click();
  const dialog = page.getByRole('dialog', { name: 'New project' });
  await dialog.getByRole('textbox', { name: 'Name' }).fill(name);
  await expect(dialog.getByText('Available')).toBeVisible();
  await dialog.getByRole('button', { name: /^Create( project)?$/ }).click();
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();

  // The star on the board.
  const star = page.getByRole('button', { name: `Favorite ${name}` });
  const saved = page.waitForResponse((response) => response.url().endsWith('/favorite'));
  await star.click();
  expect((await saved).ok()).toBe(true);
  await expect(star).toHaveAttribute('aria-pressed', 'true');

  // Opening the board was recorded for "Pick up where you left off". Other tests sign in as the
  // same user and open boards of their own meanwhile, which can push this one out of the row's
  // four, so the record is checked where every project has it.
  const projects = (await (await page.request.get('/api/v1/projects')).json()) as {
    name: string;
    lastOpenedAt?: string | null;
  }[];
  expect(projects.find((project) => project.name === name)?.lastOpenedAt).toBeTruthy();

  // The recent row is shown, and the star put the project among the favorites.
  await page.goto('/');
  await expect(page.getByRole('region', { name: 'Recent projects' })).toBeVisible();
  await page.getByRole('radio', { name: 'Favorites' }).click();
  const all = page.getByRole('region', { name: 'All projects' });
  await expect(all.getByRole('article').filter({ hasText: name })).toBeVisible();

  // Unstarred from its card, it leaves the Favorites tab.
  const unsaved = page.waitForResponse((response) => response.url().endsWith('/favorite'));
  await all
    .getByRole('article')
    .filter({ hasText: name })
    .getByRole('button', { name: `Favorite ${name}` })
    .click();
  expect((await unsaved).ok()).toBe(true);
  await expect(all.getByRole('article').filter({ hasText: name })).toBeHidden();
  expect(errors).toEqual([]);
});
