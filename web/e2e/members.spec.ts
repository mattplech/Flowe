// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { signIn, superAdmin } from './superAdmin';
import { registerUser, signInAs } from './users';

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
 * Scans the open dialogs for accessibility violations. Not in Firefox: there, Playwright's Firefox
 * crashes while axe scans any dialog that is labelled by its heading over the board, the board's
 * own "Delete column?" included, so the crash isn't the Members dialog's.
 */
async function expectAccessibleDialogs(page: Page, project: string) {
  if (project === 'firefox') {
    return;
  }
  await dialogsSettled(page);
  expect((await new AxeBuilder({ page }).include('[role="dialog"]').analyze()).violations).toEqual(
    [],
  );
}

/** Waits until no popover is animating in, so a click lands where it is aimed. */
async function popoversSettled(page: Page) {
  await page.waitForFunction(() =>
    Array.from(document.querySelectorAll('[data-trigger]')).every(
      (popover: Element) =>
        !popover.hasAttribute('data-entering') && popover.getAnimations().length === 0,
    ),
  );
}

/** Waits until no dialog is animating, so axe sees their final colors. */
async function dialogsSettled(page: Page) {
  await page.waitForFunction(() =>
    Array.from(document.querySelectorAll('[role="dialog"]')).every((dialog: Element) => {
      for (
        let element: Element | null = dialog;
        element !== null;
        element = element.parentElement
      ) {
        if (getComputedStyle(element).opacity !== '1' || element.getAnimations().length > 0) {
          return false;
        }
      }
      return true;
    }),
  );
}

test('a user is invited, accepts, is assigned to a task and unassigned with Undo', async ({
  page,
  browser,
  baseURL,
}, testInfo) => {
  test.slow();
  const isPhone = testInfo.project.name.startsWith('phone');
  const consoleErrors = collectConsoleErrors(page);
  const invitee = await registerUser(browser, baseURL ?? '', `member${testInfo.project.name}`);
  const name = `Team ${testInfo.project.name} ${String(Date.now())}`;
  await createProject(page, name);

  // The Owner invites the user as a Member (requirements §7.4).
  await page.getByRole('button', { name: 'Invite' }).click();
  const inviteStep = page.getByRole('dialog', { name: `Invite to ${name}` });
  await inviteStep
    .getByRole('searchbox', { name: 'Search by name or username' })
    .fill(invitee.username);
  await inviteStep.getByRole('option', { name: new RegExp(invitee.username) }).click();
  await inviteStep.getByRole('button', { name: /Role/ }).click();
  await page.getByRole('option', { name: 'Member', exact: true }).click();
  await expectAccessibleDialogs(page, testInfo.project.name);
  await inviteStep.getByRole('button', { name: 'Send invitation' }).click();

  const membersDialog = page.getByRole('dialog', { name: 'Members' });
  await expect(membersDialog.getByText('Pending invitations')).toBeVisible();
  await expect(membersDialog.getByText(`@${invitee.username}`)).toBeVisible();
  await expectAccessibleDialogs(page, testInfo.project.name);
  await membersDialog.getByRole('button', { name: 'Close' }).click();

  // The user sees the invitation on the home page and in the menu button's count, and accepts.
  const inviteePage = await signInAs(browser, baseURL ?? '', invitee);
  await expect(inviteePage.getByText('You have 1 pending invitation.')).toBeVisible();
  await expect(
    inviteePage.getByRole('button', { name: 'Navigation menu, 1 pending invitation' }),
  ).toBeVisible();
  await inviteePage.getByRole('button', { name: `Accept ${name}` }).click();
  await expect(inviteePage.getByRole('heading', { name: 'Project invitations' })).toBeHidden();
  await expect(inviteePage.getByText(name)).toBeVisible();

  // The Owner assigns the new member to a task, on the board's fresh data.
  await page.reload();
  await page.getByRole('button', { name: 'New task in To Do' }).click();
  const create = page.getByRole('dialog', { name: 'New task in To Do' });
  await create.getByRole('textbox', { name: 'Title' }).fill('Write the FAQ');
  await page.getByRole('button', { name: 'Create' }).click();
  await expect(create).toBeHidden();
  await page.getByRole('button', { name: /: Write the FAQ$/ }).click();

  if (isPhone) {
    // With nobody assigned, "Assign" opens the picker; afterwards the line of avatars opens the list.
    await page.getByRole('button', { name: 'Assign', exact: true }).click();
    await page.getByRole('option', { name: new RegExp(invitee.username) }).click();
    await page
      .getByRole('dialog', { name: 'Assign members' })
      .getByRole('button', { name: 'Close' })
      .click();
    await page
      .getByRole('button', { name: new RegExp(`^Assignees:.*${invitee.displayName}$`) })
      .click();
    await expect(
      page.getByRole('dialog', { name: 'Assignees' }).getByText(invitee.displayName),
    ).toBeVisible();
  } else {
    await page.getByRole('button', { name: 'Assign', exact: true }).click();
    await page.getByRole('listbox', { name: 'Members' }).waitFor();
    await popoversSettled(page);
    await page.getByRole('option', { name: new RegExp(invitee.username) }).click();
    await page.keyboard.press('Escape');
    await expect(
      page.getByRole('button', { name: `Unassign ${invitee.displayName}` }),
    ).toBeVisible();
  }

  // Removing the assignee hides them at once; Undo brings them back without a request (ADR 0041).
  await page.getByRole('button', { name: `Unassign ${invitee.displayName}` }).click();
  await expect(page.getByRole('button', { name: `Unassign ${invitee.displayName}` })).toBeHidden();
  await page.getByRole('region', { name: 'Undo' }).getByRole('button', { name: 'Undo' }).click();
  await expect(page.getByRole('button', { name: `Unassign ${invitee.displayName}` })).toBeVisible();

  expect(consoleErrors).toEqual([]);
});
