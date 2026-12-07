// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { signIn, superAdmin } from './superAdmin';

const welcome = `Welcome back, ${superAdmin.displayName}.`;

test('a user creates a project, whose board opens and which appears among all projects', async ({
  page,
}, testInfo) => {
  const consoleErrors = collectConsoleErrors(page);
  // Every browser of the run creates its own project in the one database; keys never repeat.
  const name = `Launch Plan ${testInfo.project.name} ${String(Date.now())}`;

  await page.goto('/sign-in');
  await signIn(page);
  await expect(page.getByRole('heading', { name: welcome })).toBeVisible();

  await page.getByRole('button', { name: 'New project' }).click();
  const dialog = page.getByRole('dialog', { name: 'New project' });
  await dialog.getByRole('textbox', { name: 'Name' }).fill(name);
  await expect(dialog.getByText('Available')).toBeVisible();
  const key = await dialog.getByRole('textbox', { name: 'Project key' }).inputValue();
  expect(key).toMatch(/^LP[A-Z0-9]*$/);
  await dialog.getByRole('textbox', { name: 'Description' }).fill('The **first** plan.');
  // The radio button itself is visually hidden; people click the swatch around it.
  const rose = dialog.getByRole('radio', { name: 'Rose' });
  await dialog.locator('label', { has: page.getByRole('radio', { name: 'Rose' }) }).click();
  await expect(rose).toBeChecked();
  // On phones the sheet's header has it, as "Create".
  await dialog.getByRole('button', { name: /^Create( project)?$/ }).click();

  // The new project's board opens; its card is among all projects on the home page.
  await expect(dialog).toBeHidden();
  await expect(page).toHaveURL(new RegExp(`/p/${key}$`));
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
  await page.goto('/');
  const card = page.getByRole('region', { name: 'All projects' }).getByRole('article').filter({
    hasText: name,
  });
  await expect(card).toBeVisible();
  await expect(card.getByText('You · 0 tasks')).toBeVisible();
  await expect(card.getByRole('link', { name })).toHaveAttribute('href', `/p/${key}`);
  expect(consoleErrors).toEqual([]);
});

test('the new project dialog has no accessibility violations', async ({ page }) => {
  await page.goto('/sign-in');
  await signIn(page);
  await page.getByRole('heading', { name: welcome }).waitFor();

  await page.getByRole('button', { name: 'New project' }).click();
  // Not by its name, which comes from aria-labelledby: Firefox's page process crashes when
  // Playwright and axe both compute such a name (see sign-in.spec.ts).
  await page.locator('[role="dialog"]').waitFor();

  expect((await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations).toEqual(
    [],
  );
});
