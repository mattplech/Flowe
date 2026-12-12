// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test, type Page } from '@playwright/test';
import { signIn, superAdmin } from './superAdmin';

/** Creates a project through the dialog, which opens its board. */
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

function columnNames(page: Page) {
  return page.getByRole('heading', { level: 2 });
}

async function columnMenu(page: Page, column: string, item: string) {
  await page.getByRole('button', { name: `Options for column ${column}` }).click();
  await page.getByRole('menuitem', { name: item }).click();
}

test('columns are added, renamed, moved and deleted, and stay so', async ({ page }, testInfo) => {
  // Every browser of the run creates its own project in the one database.
  await createProject(page, `Columns ${testInfo.project.name} ${String(Date.now())}`);
  await expect(columnNames(page)).toHaveText(['To Do', 'In Progress', 'Done']);

  // Phones have it in the column tabs too; either adds the column.
  await page.getByRole('button', { name: 'Add column' }).first().click();
  await expect(columnNames(page)).toHaveText(['To Do', 'In Progress', 'Column 1', 'Done']);

  await columnMenu(page, 'Column 1', 'Rename column');
  await page.getByRole('textbox', { name: 'Column name' }).fill('Review');
  await page.keyboard.press('Enter');
  await expect(columnNames(page)).toHaveText(['To Do', 'In Progress', 'Review', 'Done']);

  await columnMenu(page, 'Review', 'Move left');
  await expect(columnNames(page)).toHaveText(['To Do', 'Review', 'In Progress', 'Done']);

  // An empty column goes to the trash at once; its "Undo" popup brings it back (requirements §8.11).
  await columnMenu(page, 'In Progress', 'Delete column');
  await expect(columnNames(page)).toHaveText(['To Do', 'Review', 'Done']);
  await page.getByRole('region', { name: 'Undo' }).getByRole('button', { name: 'Undo' }).click();
  await expect(columnNames(page)).toHaveText(['To Do', 'Review', 'In Progress', 'Done']);

  await columnMenu(page, 'In Progress', 'Delete column');
  await expect(columnNames(page)).toHaveText(['To Do', 'Review', 'Done']);

  await page.reload();
  await expect(columnNames(page)).toHaveText(['To Do', 'Review', 'Done']);
});

test('a name another column has is refused at the field', async ({ page }, testInfo) => {
  await createProject(page, `Names ${testInfo.project.name} ${String(Date.now())}`);

  await columnMenu(page, 'To Do', 'Rename column');
  await page.getByRole('textbox', { name: 'Column name' }).fill('done');
  await page.keyboard.press('Enter');

  await expect(page.getByRole('alert')).toHaveText(
    'Another column of this project already has this name.',
  );
  await page.keyboard.press('Escape');
  await expect(columnNames(page).first()).toHaveText('To Do');
});

test('the board has no accessibility violations', async ({ page }, testInfo) => {
  await createProject(page, `Accessible ${testInfo.project.name} ${String(Date.now())}`);

  expect((await new AxeBuilder({ page }).include('main').analyze()).violations).toEqual([]);
});

test('a column is renamed by double-clicking its name with a mouse', async ({ page }, testInfo) => {
  test.skip(testInfo.project.name.startsWith('phone'), 'Phones have no mouse.');
  await createProject(page, `Double ${testInfo.project.name} ${String(Date.now())}`);

  await page.getByRole('button', { name: 'In Progress', exact: true }).dblclick();
  await page.getByRole('textbox', { name: 'Column name' }).fill('Doing');
  await page.keyboard.press('Enter');

  await expect(columnNames(page)).toHaveText(['To Do', 'Doing', 'Done']);
});

test('the board fits the window', async ({ page }, testInfo) => {
  const phone = testInfo.project.name.startsWith('phone');
  await createProject(page, `Fits ${testInfo.project.name} ${String(Date.now())}`);

  // The columns end above the window's bottom edge.
  const viewport = page.viewportSize();
  const column = await page.getByRole('region', { name: 'To Do' }).boundingBox();
  expect(column).not.toBeNull();
  expect(viewport).not.toBeNull();
  if (column !== null && viewport !== null) {
    expect(column.y + column.height).toBeLessThanOrEqual(viewport.height);
  }

  // On desktops the footer stays in view; on phones it waits below the window's edge.
  const footer = page.getByRole('contentinfo');
  if (phone) {
    await expect(footer).not.toBeInViewport();
    // The next column peeks in at the edge.
    await expect(page.getByRole('region', { name: 'In Progress' })).toBeInViewport();
  } else {
    await expect(footer).toBeInViewport();
  }
});

test('on phones a column between others is centred, with its neighbours peeking in', async ({
  page,
}, testInfo) => {
  test.skip(!testInfo.project.name.startsWith('phone'), 'Phones only.');
  await createProject(page, `Centred ${testInfo.project.name} ${String(Date.now())}`);

  // "Add column" is also the "+" at the end of the column tabs; the new column comes into view.
  await page
    .getByRole('navigation', { name: 'Columns' })
    .getByRole('button', { name: 'Add column' })
    .click();
  await expect(page.getByRole('region', { name: 'Column 1' })).toBeInViewport();

  await page
    .getByRole('navigation', { name: 'Columns' })
    .getByRole('button', { name: /In Progress/ })
    .click();
  const column = page.getByRole('region', { name: 'In Progress' });
  await expect(async () => {
    const box = await column.boundingBox();
    const width = page.viewportSize()?.width ?? 0;
    expect(box).not.toBeNull();
    expect(Math.abs((box?.x ?? 0) + (box?.width ?? 0) / 2 - width / 2)).toBeLessThan(2);
  }).toPass();
  await expect(page.getByRole('region', { name: 'To Do' })).toBeInViewport();
  await expect(page.getByRole('region', { name: 'Column 1' })).toBeInViewport();
});

test('on phones "Add column" slides beneath the last column beside the done column', async ({
  page,
}, testInfo) => {
  test.skip(!testInfo.project.name.startsWith('phone'), 'Phones only.');
  await createProject(page, `Slides ${testInfo.project.name} ${String(Date.now())}`);
  const tabs = page.getByRole('navigation', { name: 'Columns' });
  const scroller = page.getByRole('region', { name: 'In Progress' }).locator('xpath=../..');

  // Beside the done column, the last column covers the button.
  await tabs.getByRole('button', { name: /Done/ }).click();
  await expect(async () => {
    const covered = await page.evaluate(() => {
      const button = document.querySelector('section + button[aria-label="Add column"]');
      if (button === null) {
        return false;
      }
      const box = button.getBoundingClientRect();
      const top = document.elementFromPoint(box.left + box.width / 2, box.top + box.height / 2);
      return top?.closest('section')?.getAttribute('aria-label') === 'In Progress';
    });
    expect(covered).toBe(true);
  }).toPass();
  await expect(tabs.getByRole('button', { name: /Done/ })).toHaveAttribute('aria-current', 'true');

  // Scrolling back from the done column, once the board has settled there, comes to rest on
  // the column, centred. The board notices it has settled after a short pause in scrolling.
  await expect(async () => {
    expect(
      await scroller.evaluate(
        (element) => element.scrollWidth - element.clientWidth - element.scrollLeft,
      ),
    ).toBeLessThan(1);
  }).toPass();
  await page.waitForTimeout(300);
  await scroller.evaluate((element) => {
    element.scrollBy({ left: -80 });
  });
  const column = page.getByRole('region', { name: 'In Progress' });
  await expect(async () => {
    const box = await column.boundingBox();
    const width = page.viewportSize()?.width ?? 0;
    expect(Math.abs((box?.x ?? 0) + (box?.width ?? 0) / 2 - width / 2)).toBeLessThan(2);
  }).toPass();
  const inProgressTab = tabs.getByRole('button', { name: /In Progress/ });
  await expect(inProgressTab).toHaveAttribute('aria-current', 'true');

  // Within the column and the button, the board scrolls freely, so the button can be brought in.
  const button = page.locator('section + button[aria-label="Add column"]');
  await button.evaluate((element) => {
    element.scrollIntoView({ inline: 'end' });
  });
  await expect(button).toBeInViewport({ ratio: 1 });
  // The column's tab stays highlighted while its button is in view.
  await page.waitForTimeout(300);
  await expect(inProgressTab).toHaveAttribute('aria-current', 'true');
});
