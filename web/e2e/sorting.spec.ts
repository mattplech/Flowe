// SPDX-License-Identifier: AGPL-3.0-or-later

import { expect, test, type Locator, type Page } from '@playwright/test';
import { collectConsoleErrors } from './consoleErrors';
import { signIn, superAdmin } from './superAdmin';

// Requirements §8.4 and §8.5: each user's own sort mode per column, and dragging into and within
// sorted columns. Phones drag by touch, one column a screen, so these run on desktops.

/**
 * Creates a project with tasks through the API, as the signed-in page, then opens its board once.
 * Every browser of a run signs in as the same user, who shares one write limit and one limit of
 * board loads, so these tests make as few requests as they can. Each new task goes to the top of
 * its column's manual order.
 */
async function projectWithTasks(page: Page, name: string, tasks: Record<string, string[]>) {
  await page.goto('/sign-in');
  await signIn(page);
  await page.getByRole('heading', { name: `Welcome back, ${superAdmin.displayName}.` }).waitFor();
  const key = await page.evaluate(
    async ({ name, tasks }) => {
      const session = (await (await fetch('/api/v1/session')).json()) as { csrfToken: string };
      const post = async (path: string, body: object) => {
        const response = await fetch(path, {
          method: 'POST',
          headers: { 'Content-Type': 'application/json', 'X-CSRF-Token': session.csrfToken },
          body: JSON.stringify(body),
        });
        if (!response.ok) {
          throw new Error(`${path} failed with ${String(response.status)}.`);
        }
        return (await response.json()) as { key: string };
      };
      const { key } = await post('/api/v1/projects', { name, color: 'teal' });
      const board = (await (await fetch(`/api/v1/projects/${key}/board`)).json()) as {
        columns: { id: string; name: string }[];
      };
      for (const [columnName, titles] of Object.entries(tasks)) {
        const columnId = board.columns.find((column) => column.name === columnName)?.id;
        for (const title of titles) {
          await post(`/api/v1/projects/${key}/tasks`, { columnId, title });
        }
      }
      return key;
    },
    { name, tasks },
  );
  await page.goto(`/p/${key}`);
  await expect(page.getByRole('heading', { level: 1, name })).toBeVisible();
}

function column(page: Page, name: string): Locator {
  return page.getByRole('region', { name, exact: true });
}

function titles(page: Page, name: string): Locator {
  return column(page, name).getByRole('listitem').locator('bdi');
}

function card(page: Page, title: string): Locator {
  return page.getByRole('button', { name: new RegExp(`-[0-9]+: ${title}$`) });
}

/** Chooses a sort mode in the column's sort menu and waits until the server has it. */
async function sortColumn(page: Page, name: string, mode: string) {
  await column(page, name)
    .getByRole('button', { name: `Sort column ${name}` })
    .click();
  const saved = page.waitForResponse((response) => response.url().endsWith('/sort-mode'));
  await page.getByRole('menuitemradio', { name: mode }).click();
  expect((await saved).ok()).toBe(true);
}

/** Drags with the mouse in small steps, grabbing the element 12 px below its top. */
async function drag(page: Page, from: Locator, to: { x: number; y: number }) {
  const box = await from.boundingBox();
  if (box === null) {
    throw new Error('Nothing to drag.');
  }
  const x = box.x + box.width / 2;
  await page.mouse.move(x, box.y + 12);
  await page.mouse.down();
  await page.mouse.move(x, box.y + 24, { steps: 4 });
  await page.mouse.move(to.x, to.y, { steps: 20 });
  await page.mouse.up();
}

test('a column is sorted for its user only, and a drag within it offers manual sorting', async ({
  page,
}, testInfo) => {
  test.skip(
    testInfo.project.name.startsWith('phone'),
    'Phones drag by touch, one column a screen.',
  );
  const errors = collectConsoleErrors(page);
  await projectWithTasks(page, `Sorted ${testInfo.project.name} ${String(Date.now())}`, {
    'To Do': ['Banana', 'Cherry', 'Apple'],
  });
  await expect(titles(page, 'To Do')).toHaveText(['Apple', 'Cherry', 'Banana']);

  await sortColumn(page, 'To Do', 'Title A–Z');
  await expect(titles(page, 'To Do')).toHaveText(['Apple', 'Banana', 'Cherry']);
  await expect(column(page, 'To Do').getByText('Sorted by title, A–Z')).toBeVisible();
  await page.reload();
  await expect(titles(page, 'To Do')).toHaveText(['Apple', 'Banana', 'Cherry']);

  // Dragging the first card below the last changes nothing, and nothing is sent.
  let moves = 0;
  page.on('request', (request) => {
    if (request.url().endsWith('/move')) {
      moves++;
    }
  });
  const last = await card(page, 'Cherry').boundingBox();
  await drag(page, card(page, 'Apple'), {
    x: (last?.x ?? 0) + (last?.width ?? 0) / 2,
    y: (last?.y ?? 0) + (last?.height ?? 0) + 4,
  });
  await expect(page.getByText(/is sorted: Title A–Z\./)).toBeVisible();
  await expect(titles(page, 'To Do')).toHaveText(['Apple', 'Banana', 'Cherry']);
  expect(moves).toBe(0);

  // "Switch to manual" shows the manual order every member shares.
  const saved = page.waitForResponse((response) => response.url().endsWith('/sort-mode'));
  await page.getByRole('button', { name: 'Switch to manual' }).click();
  expect((await saved).ok()).toBe(true);
  await expect(titles(page, 'To Do')).toHaveText(['Apple', 'Cherry', 'Banana']);
  await expect(column(page, 'To Do').getByText(/^Sorted/)).toBeHidden();
  expect(errors).toEqual([]);
});

test('a card dropped into a sorted column glides to its sorted place, off-screen too', async ({
  page,
}, testInfo) => {
  test.skip(testInfo.project.name !== 'chromium', 'One browser is enough for the glide.');
  const errors = collectConsoleErrors(page);
  // A short window, so a few cards are more than a column shows.
  await page.setViewportSize({ width: 1280, height: 640 });
  await projectWithTasks(page, `Glide ${testInfo.project.name} ${String(Date.now())}`, {
    'To Do': Array.from({ length: 8 }, (_, index) => `Task ${String(index + 10)}`),
    'In Progress': ['Zulu'],
  });
  await sortColumn(page, 'To Do', 'Title A–Z');
  // Zulu's sorted place, the last, is out of the column's view.
  await expect(card(page, 'Task 17')).not.toBeInViewport();

  // Dropped at the top of To Do, where the sort can't keep it: Zulu goes last, out of view.
  const list = await column(page, 'To Do').getByRole('list').boundingBox();
  const saved = page.waitForResponse(
    (response) => response.request().method() === 'POST' && response.url().endsWith('/move'),
  );
  await drag(page, card(page, 'Zulu'), { x: (list?.x ?? 0) + 40, y: (list?.y ?? 0) + 20 });
  expect((await saved).ok()).toBe(true);

  await expect(titles(page, 'To Do').last()).toHaveText('Zulu');
  await expect(card(page, 'Zulu')).toBeInViewport();

  // In the manual order it went to the bottom, not where it was dropped.
  await sortColumn(page, 'To Do', 'Manual');
  await expect(titles(page, 'To Do').last()).toHaveText('Zulu');
  await expect(titles(page, 'To Do').first()).toHaveText('Task 17');
  expect(errors).toEqual([]);
});
