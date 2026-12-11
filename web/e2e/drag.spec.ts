// SPDX-License-Identifier: AGPL-3.0-or-later

import { expect, test, type Locator, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { signIn, superAdmin } from './superAdmin';
import { registerUser, signInAs } from './users';

/** Signs in as the Super Admin and creates a project through the dialog, which opens its board. */
async function createProject(page: Page, name: string) {
  await page.goto('/sign-in');
  await signIn(page);
  await page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }).waitFor();
  await newProject(page, name);
}

/** Creates a project through the dialog on the home page, which opens its board. */
async function newProject(page: Page, name: string) {
  await page.getByRole('button', { name: 'New project' }).click();
  const dialog = page.getByRole('dialog', { name: 'New project' });
  await dialog.getByRole('textbox', { name: 'Name' }).fill(name);
  await expect(dialog.getByText('Available')).toBeVisible();
  // On phones the sheet's header has it, as "Create".
  await dialog.getByRole('button', { name: /^Create( project)?$/ }).click();
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
}

/** Creates tasks in To Do through its "New task"; each new one goes to the top. */
async function createTasks(page: Page, ...titles: string[]) {
  for (const title of titles) {
    await page.getByRole('button', { name: 'New task in To Do' }).click();
    const dialog = page.getByRole('dialog', { name: 'New task in To Do' });
    await dialog.getByRole('textbox', { name: 'Title' }).fill(title);
    await page.getByRole('button', { name: 'Create' }).click();
    await expect(dialog).toBeHidden();
  }
}

function column(page: Page, name: string): Locator {
  return page.getByRole('region', { name, exact: true });
}

/** The titles of a column's cards, top to bottom. */
function titles(page: Page, name: string): Locator {
  return column(page, name).getByRole('listitem').locator('bdi');
}

function card(page: Page, title: string): Locator {
  return page.getByRole('button', { name: new RegExp(`-[0-9]+: ${title}$`) });
}

/**
 * The answer to the next move. A move shows at once, so a test waits for the server to have it
 * before reloading; a reload would cancel it on the way.
 */
function moveSaved(page: Page) {
  return page.waitForResponse(
    (response) => response.request().method() === 'POST' && response.url().endsWith('/move'),
  );
}

/**
 * Drags with the mouse, in small steps, as a hand does: a drag starts after 5 px. It grabs the
 * element 12 px below its top, `fromRight` px from its right edge or else at its middle.
 */
async function drag(page: Page, from: Locator, to: { x: number; y: number }, fromRight?: number) {
  const box = await from.boundingBox();
  if (box === null) {
    throw new Error('Nothing to drag.');
  }
  const x = fromRight === undefined ? box.x + box.width / 2 : box.x + box.width - fromRight;
  await page.mouse.move(x, box.y + 12);
  await page.mouse.down();
  await page.mouse.move(x, box.y + 24, { steps: 4 });
  await page.mouse.move(to.x, to.y, { steps: 20 });
  const saved = moveSaved(page);
  await page.mouse.up();
  expect((await saved).ok()).toBe(true);
}

/**
 * Picks the focused card up with Space. dnd-kit listens for the key that drops it from a timer it
 * sets on picking up, so the next key waits until the page's pending timers have run; a person's
 * next key press always comes later than that.
 */
async function pickUp(page: Page) {
  await page.keyboard.press('Space');
  await expect(page.getByText(/^Picked up /)).toBeAttached();
  await page.evaluate(() => new Promise((resolve) => setTimeout(resolve, 0)));
}

async function pointIn(locator: Locator, where: 'top' | 'bottom' = 'top') {
  const box = await locator.boundingBox();
  if (box === null) {
    throw new Error('The target is not on screen.');
  }
  return { x: box.x + box.width / 2, y: where === 'top' ? box.y + 8 : box.y + box.height - 8 };
}

test('cards are dragged with the mouse within and between columns, and stay there', async ({
  page,
}, testInfo) => {
  test.skip(
    testInfo.project.name.startsWith('phone'),
    'Phones drag by touch, one column a screen.',
  );
  const errors = collectConsoleErrors(page);
  await createProject(page, `Drag ${testInfo.project.name} ${String(Date.now())}`);
  await createTasks(page, 'Third', 'Second', 'First');
  await expect(titles(page, 'To Do')).toHaveText(['First', 'Second', 'Third']);

  // Within the column: the first card goes below the second.
  const second = await card(page, 'Second').boundingBox();
  await drag(page, card(page, 'First'), {
    x: (second?.x ?? 0) + (second?.width ?? 0) / 2,
    y: (second?.y ?? 0) + (second?.height ?? 0) + 4,
  });
  await expect(titles(page, 'To Do')).toHaveText(['Second', 'First', 'Third']);

  // To another column, which is empty.
  await drag(
    page,
    card(page, 'Third'),
    await pointIn(column(page, 'In Progress').getByRole('list')),
  );
  await expect(titles(page, 'In Progress')).toHaveText(['Third']);

  // Into the done column, which completes the task.
  await drag(
    page,
    card(page, 'Second'),
    await pointIn(column(page, 'Done, the done column').getByRole('list')),
  );
  await expect(card(page, 'Second')).toContainText('Completed just now');

  await page.reload();
  await expect(titles(page, 'To Do')).toHaveText(['First']);
  await expect(titles(page, 'In Progress')).toHaveText(['Third']);
  await expect(card(page, 'Second')).toContainText('Completed just now');
  expect(errors).toEqual([]);
});

test('a card is moved with the keyboard and each place is announced', async ({
  page,
}, testInfo) => {
  await createProject(page, `Keys ${testInfo.project.name} ${String(Date.now())}`);
  await createTasks(page, 'Bottom', 'Top');

  await card(page, 'Top').focus();
  await pickUp(page);
  await expect(
    page.getByText(/^Picked up [A-Z0-9]+-2, position 1 of 2 in To Do\.$/),
  ).toBeAttached();
  await page.keyboard.press('ArrowDown');
  await expect(page.getByText(/^[A-Z0-9]+-2, position 2 of 2 in To Do$/)).toBeAttached();
  await page.keyboard.press('ArrowRight');
  await expect(page.getByText(/^[A-Z0-9]+-2, position 1 of 1 in In Progress$/)).toBeAttached();
  await page.keyboard.press('Space');
  await expect(
    page.getByText(/^Dropped [A-Z0-9]+-2, position 1 of 1 in In Progress\.$/),
  ).toBeAttached();

  // Focus follows the card, and Enter still opens it.
  await expect(card(page, 'Top')).toBeFocused();
  await expect(titles(page, 'In Progress')).toHaveText(['Top']);
  await page.keyboard.press('Enter');
  await expect(page).toHaveURL(/\?task=[A-Z0-9]+-2$/);
});

test('a column is dragged by its header', async ({ page }, testInfo) => {
  test.skip(
    testInfo.project.name.startsWith('phone'),
    'Phones drag by touch, one column a screen.',
  );
  await createProject(page, `Columns ${testInfo.project.name} ${String(Date.now())}`);
  const headings = page.getByRole('heading', { level: 2 });
  await expect(headings).toHaveText(['To Do', 'In Progress', 'Done']);

  // Grabbed beside the sort button and the column menu, on the header's free space; its
  // controls don't start drags.
  const toDo = await column(page, 'To Do').boundingBox();
  await drag(
    page,
    column(page, 'In Progress').locator('header'),
    { x: (toDo?.x ?? 0) + 16, y: (toDo?.y ?? 0) + 16 },
    96,
  );

  await expect(headings).toHaveText(['In Progress', 'To Do', 'Done']);
  await page.reload();
  await expect(headings).toHaveText(['In Progress', 'To Do', 'Done']);
});

test('fifty quick moves in a row stay within the rate limits', async ({
  browser,
  baseURL,
}, testInfo) => {
  test.skip(testInfo.project.name !== 'chromium', 'One browser is enough to check the limits.');
  // Fifty drags, each waiting for its answer.
  test.setTimeout(120_000);
  // A user of its own: limits count per user, and the other tests' requests, all made as the
  // Super Admin they share, would otherwise count against this one's.
  const user = await registerUser(browser, baseURL ?? '', 'quick');
  const page = await signInAs(browser, baseURL ?? '', user);
  await newProject(page, `Quick ${testInfo.project.name} ${String(Date.now())}`);
  await createTasks(page, 'Bottom', 'Top');

  // The architecture's calibration: fast dragging stays well within the per-user write limit.
  // Each drag puts the top card below the other; every one is saved, none refused.
  for (let move = 0; move < 50; move++) {
    const cards = column(page, 'To Do').getByRole('listitem');
    const lower = await cards.nth(1).boundingBox();
    await drag(page, cards.nth(0).getByRole('button'), {
      x: (lower?.x ?? 0) + (lower?.width ?? 0) / 2,
      y: (lower?.y ?? 0) + (lower?.height ?? 0) + 4,
    });
  }

  await expect(page.getByRole('alert')).toBeHidden();
  await page.reload();
  await expect(titles(page, 'To Do')).toHaveText(['Top', 'Bottom']);
});

test('on a phone a card is dragged after a long press', async ({ page, context }, testInfo) => {
  test.skip(
    testInfo.project.name !== 'phone-android',
    'Touch is sent through Chromium’s DevTools.',
  );
  await createProject(page, `Touch ${testInfo.project.name} ${String(Date.now())}`);
  await createTasks(page, 'Third', 'Second', 'First');

  const box = await card(page, 'First').boundingBox();
  const touch = await context.newCDPSession(page);
  const x = (box?.x ?? 0) + (box?.width ?? 0) / 2;
  const y = (box?.y ?? 0) + 20;
  await touch.send('Input.dispatchTouchEvent', { type: 'touchStart', touchPoints: [{ x, y }] });
  // A long press picks the card up; a swipe would scroll instead (requirements §13.5).
  await expect(page.getByText(/^Picked up /)).toBeAttached();
  for (let step = 1; step <= 10; step++) {
    await touch.send('Input.dispatchTouchEvent', {
      type: 'touchMove',
      touchPoints: [{ x, y: y + step * 25 }],
    });
  }
  const saved = moveSaved(page);
  await touch.send('Input.dispatchTouchEvent', { type: 'touchEnd', touchPoints: [] });
  expect((await saved).ok()).toBe(true);

  await expect(titles(page, 'To Do')).toHaveText(['Second', 'Third', 'First']);
  await page.reload();
  await expect(titles(page, 'To Do')).toHaveText(['Second', 'Third', 'First']);
});
