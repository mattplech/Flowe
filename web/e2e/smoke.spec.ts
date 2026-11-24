// SPDX-License-Identifier: AGPL-3.0-or-later

import AxeBuilder from '@axe-core/playwright';
import { expect, test } from '@playwright/test';

test('the sign-in page loads, with the source code link in its footer', async ({ page }) => {
  await page.goto('/sign-in');

  await expect(page).toHaveTitle('Flowe');
  await expect(page.getByRole('heading', { name: 'Sign in' })).toBeVisible();
  await expect(
    page.getByRole('contentinfo').getByRole('link', { name: 'Source code' }),
  ).toBeVisible();
});

test('the sign-in page has no accessibility violations', async ({ page }) => {
  await page.goto('/sign-in');
  // Firefox's page process can crash during the scan if a retried toBeVisible() came first;
  // waitFor() checks the same and leaves nothing behind.
  await page.getByRole('heading', { name: 'Sign in' }).waitFor();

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
