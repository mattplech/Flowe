// SPDX-License-Identifier: AGPL-3.0-or-later

import type { APIRequestContext, Browser, Page } from '@playwright/test';
import { superAdmin } from './superAdmin';

/** A user a test registered for itself. */
export interface TestUser {
  username: string;
  password: string;
  displayName: string;
}

/**
 * Registers a user of the test's own, so a test can change that user's settings without touching
 * the Super Admin that the other tests share. The Super Admin creates an invite link through the
 * API, as the admin area does, and the new user registers with it. Each invite link counts against
 * the Super Admin's hourly limit, so a spec registers one user and shares it between its tests.
 */
export async function registerUser(
  browser: Browser,
  baseURL: string,
  name: string,
): Promise<TestUser> {
  const admin = await browser.newContext({ baseURL });
  const token = await inviteToken(admin.request, baseURL);
  const user = {
    username: `${name}${String(Date.now())}`.replace(/[^a-z0-9]/gi, '').slice(0, 32),
    password: 'pumpkin lantern orchard',
    displayName: 'Mary Somerville',
  };
  await admin.close();

  // Registering is for people who aren't signed in: a fresh context, without the admin's session.
  const visitor = await browser.newContext({ baseURL });
  const registered = await visitor.request.post('/api/v1/registration', {
    headers: { Origin: baseURL },
    data: { ...user, timeZone: 'Europe/Prague', inviteToken: token },
  });
  if (!registered.ok()) {
    throw new Error(
      `Registration failed: ${String(registered.status())} ${await registered.text()}`,
    );
  }
  await visitor.close();
  return user;
}

/** Signs the user in, in a browser context of its own, and waits for the home page. */
export async function signInAs(browser: Browser, baseURL: string, user: TestUser): Promise<Page> {
  const page = await (await browser.newContext({ baseURL })).newPage();
  await page.goto('/sign-in');
  await page.getByLabel('Username').fill(user.username);
  await page.getByLabel('Password', { exact: true }).fill(user.password);
  await page.getByRole('button', { name: 'Sign in' }).click();
  await page.getByRole('heading', { name: `Welcome back, ${user.displayName}.` }).waitFor();
  return page;
}

async function inviteToken(request: APIRequestContext, baseURL: string): Promise<string> {
  const headers = { Origin: baseURL };
  await request.post('/api/v1/auth/sign-in', {
    headers,
    data: { username: superAdmin.username, password: superAdmin.password },
  });
  const session = (await (await request.get('/api/v1/session')).json()) as { csrfToken: string };
  const created = await request.post('/api/v1/admin/invites', {
    headers: { ...headers, 'X-CSRF-Token': session.csrfToken },
    data: { expiresInDays: 1 },
  });
  const { url } = (await created.json()) as { url: string };
  return new URL(url).hash.replace('#invite=', '');
}
