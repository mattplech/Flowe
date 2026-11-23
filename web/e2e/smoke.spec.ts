// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

test('the start page loads', async ({ page }) => {
  await page.goto('/');

  await expect(page).toHaveTitle('Flowe');
  await expect(page.getByRole('heading', { name: 'Flowe' })).toBeVisible();
});

test('the start page has no accessibility violations', async ({ page }) => {
  await page.goto('/');
  await expect(page.getByRole('heading', { name: 'Flowe' })).toBeVisible();

  const results = await new AxeBuilder({ page }).analyze();

  expect(results.violations).toEqual([]);
});

test('every page of the web app is served by the app', async ({ page }) => {
  const response = await page.goto('/any/page/of/the/app');

  expect(response?.status()).toBe(200);
  await expect(page).toHaveTitle('Flowe');
});

test('paths the server answers itself are never served the app', async ({ request }) => {
  for (const path of ['/api/unknown', '/mcp/unknown', '/oauth/unknown']) {
    const response = await request.get(path);

    expect(response.status(), path).toBe(404);
  }
});

test('the health endpoint answers', async ({ request }) => {
  const response = await request.get('/health');

  expect(response.status()).toBe(200);
});
