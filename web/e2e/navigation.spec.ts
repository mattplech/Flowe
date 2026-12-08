// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { signIn, superAdmin } from './superAdmin';

/** Creates a project through the dialog on the home page, which opens its board. */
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

test('the navigation menu finds a project and opens its board', async ({ page }, testInfo) => {
  const consoleErrors = collectConsoleErrors(page);
  // Every browser of the run creates its own project in the one database.
  const name = `Menu ${testInfo.project.name} ${String(Date.now())}`;
  await createProject(page, name);
  const menuButton = page.getByRole('button', { name: 'Navigation menu' });
  const menu = page.getByRole('navigation', { name: 'Navigation menu' });
  const project = menu.getByRole('link', { name: new RegExp(`^${name} `) });

  // The project open on the board is marked.
  await menuButton.click();
  await expect(menu).toBeVisible();
  await expect(menuButton).toHaveAttribute('aria-expanded', 'true');
  await expect(project).toHaveAttribute('aria-current', 'page');

  // The first Escape clears the filter, the second closes the menu.
  const filter = menu.getByRole('searchbox', { name: 'Filter projects' });
  await filter.fill(name);
  await expect(menu.getByRole('link')).toHaveCount(1);
  await filter.press('Escape');
  await expect(filter).toHaveValue('');
  await filter.press('Escape');
  await expect(menu).toBeHidden();
  await expect(menuButton).toBeFocused();

  // From another page, the project opens its board, and the menu closes.
  await page.getByRole('link', { name: 'Flowe', exact: true }).click();
  await page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }).waitFor();
  await menuButton.click();
  await project.click();
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
  await expect(menu).toBeHidden();

  // The menu button closes it too.
  await menuButton.click();
  await expect(menu).toBeVisible();
  await menuButton.click();
  await expect(menu).toBeHidden();
  expect(consoleErrors).toEqual([]);
});

test('the navigation menu has no accessibility violations', async ({ page }) => {
  await page.goto('/sign-in');
  await signIn(page);
  await page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }).waitFor();

  await page.getByRole('button', { name: 'Navigation menu' }).click();
  const menu = page.getByRole('navigation', { name: 'Navigation menu' });
  await expect(menu).toBeVisible();
  // The panel has finished sliding in, so its colors are checked as they are seen.
  await expect(menu).toHaveCSS('transform', 'none');

  expect((await new AxeBuilder({ page }).include('header').analyze()).violations).toEqual([]);
});
