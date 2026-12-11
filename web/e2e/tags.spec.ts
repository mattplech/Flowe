// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { dialogsSettled } from './dialogs';
import { registerUser, signInAs } from './users';

// Requirements §7.1 and §8.6: project tags from the create-project dialog to the home page, and
// task tags from the project settings to a task and its card.

test('project tags and task tags are created and shown where they belong', async ({
  browser,
  baseURL,
}, testInfo) => {
  test.slow();
  // A user of its own: the other tests create their projects as the Super Admin they share, whose
  // project key checks are limited per minute (requirements §7.1).
  const user = await registerUser(browser, baseURL ?? '', 'tags');
  const page = await signInAs(browser, baseURL ?? '', user);
  const errors = collectConsoleErrors(page);
  const name = `Tagged ${testInfo.project.name} ${String(Date.now())}`;

  // A project tag added in the create-project dialog is saved with the project.
  await page.getByRole('button', { name: 'New project' }).click();
  const creation = page.getByRole('dialog', { name: 'New project' });
  await creation.getByRole('textbox', { name: 'Name' }).fill(name);
  await expect(creation.getByText('Available')).toBeVisible();
  await creation.getByRole('button', { name: 'New project tag' }).click();
  const newProjectTag = creation.getByRole('group', { name: 'New tag' });
  await newProjectTag.getByRole('textbox', { name: 'Name' }).fill('Q1');
  await newProjectTag.getByRole('button', { name: 'Add' }).click();
  await expect(creation.getByRole('list', { name: 'Project tags' })).toHaveText('Q1');
  await creation.getByRole('button', { name: /^Create( project)?$/ }).click();
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
  const board = page.url();

  // A task tag created in the project settings.
  await page.goto(`${board}?settings`);
  const settings = page.getByRole('dialog', { name: 'Project settings' });
  await settings.getByRole('tab', { name: 'Task tags' }).click();
  await settings.getByRole('button', { name: 'New task tag' }).click();
  // Not in Firefox, whose Playwright build crashes while axe scans a dialog over the board (see
  // members.spec.ts).
  if (testInfo.project.name !== 'firefox') {
    await dialogsSettled(page);
    expect(
      (await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations,
    ).toEqual([]);
  }
  await settings.getByRole('textbox', { name: 'Name' }).fill('Design');
  // The swatch's label covers its radio button, as the project color's does (projects.spec.ts).
  await settings.locator('label', { has: page.getByRole('radio', { name: 'Rose' }) }).click();
  await settings.getByRole('button', { name: 'Add' }).click();
  await expect(settings.getByRole('list', { name: 'Task tags' })).toContainText('Design');
  await settings.getByRole('button', { name: 'Close' }).click();

  // Added to a task from its picker, the tag shows in the dialog and on the card.
  await page.getByRole('button', { name: 'New task in To Do' }).click();
  const newTask = page.getByRole('dialog', { name: 'New task in To Do' });
  await newTask.getByRole('textbox', { name: 'Title' }).fill('Pricing page copy');
  await page.getByRole('button', { name: 'Create' }).click();
  await expect(newTask).toBeHidden();
  await page.getByRole('button', { name: /-1: Pricing page copy$/ }).click();
  const detail = page.getByRole('dialog', { name: /Pricing page copy/ });
  const added = page.waitForResponse((response) => /\/tags\/[0-9a-f-]+$/.test(response.url()));
  await detail.getByRole('button', { name: 'Add tag' }).click();
  await page.getByRole('option', { name: 'Design' }).click();
  expect((await added).ok()).toBe(true);
  await page.keyboard.press('Escape');
  await expect(detail.getByText('Design').first()).toBeVisible();
  await page.goto(board);
  await expect(page.getByRole('button', { name: /-1: Pricing page copy$/ })).toContainText(
    'Design',
  );

  // The project tag is on the project's card on the home page.
  await page.goto('/');
  await expect(
    page
      .getByRole('region', { name: 'All projects' })
      .getByRole('article')
      .filter({ hasText: name }),
  ).toContainText('Q1');
  expect(errors).toEqual([]);
});
