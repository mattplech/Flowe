// SPDX-License-Identifier: AGPL-3.0-or-later

import type { QueryClient } from '@tanstack/react-query';
import { redirect } from '@tanstack/react-router';
import { ApiError } from '../../shared/api';
import { sessionQuery, systemStatusQuery, type SystemPermission } from './api';
import { safeReturnUrl } from './returnUrl';

/**
 * The checks before a page opens. The server enforces every rule again (requirements §5.2); these
 * only decide which page to show. Each uses the cached answer when there is one, so navigating
 * between pages doesn't ask the server again.
 */

/** Pages of the signed-in app. Before setup every page is the setup page (requirements §6.2). */
export async function requireSignedIn(queryClient: QueryClient, currentHref: string) {
  await requireSetupCompleted(queryClient);
  if (!(await isSignedIn(queryClient))) {
    throw redirect({ to: '/sign-in', search: { returnUrl: currentHref } });
  }
}

/**
 * Pages of the admin area, each for users with its system permission (requirements §6.8). Others
 * go to the home page. Inside the signed-in app, so the session is loaded already.
 */
export async function requireSystemPermission(
  queryClient: QueryClient,
  permission: SystemPermission | 'any',
) {
  const { user } = await queryClient.query({ ...sessionQuery, staleTime: 'static' });
  const allowed =
    permission === 'any'
      ? user.systemPermissions.length > 0
      : user.systemPermissions.includes(permission);
  if (!allowed) {
    throw redirect({ to: '/' });
  }
}

/** The sign-in page, which a signed-in user skips. */
export async function requireSignedOut(queryClient: QueryClient, returnUrl: string | undefined) {
  await requireSetupCompleted(queryClient);
  if (await isSignedIn(queryClient)) {
    throw redirect({ href: safeReturnUrl(returnUrl) });
  }
}

/** The setup page, which exists only until setup is complete. */
export async function requireSetupRequired(queryClient: QueryClient) {
  const status = await queryClient.query({ ...systemStatusQuery, staleTime: 'static' });
  if (!status.setupRequired) {
    throw redirect({ to: '/sign-in' });
  }
}

async function requireSetupCompleted(queryClient: QueryClient) {
  const status = await queryClient.query({ ...systemStatusQuery, staleTime: 'static' });
  if (status.setupRequired) {
    throw redirect({ to: '/setup' });
  }
}

async function isSignedIn(queryClient: QueryClient): Promise<boolean> {
  try {
    await queryClient.query({ ...sessionQuery, staleTime: 'static' });
    return true;
  } catch (error) {
    if (error instanceof ApiError && error.status === 401) {
      return false;
    }
    throw error;
  }
}
