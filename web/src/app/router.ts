// SPDX-License-Identifier: AGPL-3.0-or-later

import type { QueryClient } from '@tanstack/react-query';
import { createRouter, defaultStringifySearch, type RouterHistory } from '@tanstack/react-router';
import { routeTree } from './routeTree.gen';

/**
 * The search part of an address. A parameter without a value, such as `?details` for Project
 * details (requirements §7.1), is written without the `=` the default would leave after it.
 */
export function stringifySearch(search: Record<string, unknown>): string {
  return defaultStringifySearch(search).replace(/=(?=&|$)/g, '');
}

/** The app's router. Routes check access before they load, using the query client. Tests pass a memory history. */
export function createAppRouter(queryClient: QueryClient, history?: RouterHistory) {
  return createRouter({
    routeTree,
    context: { queryClient },
    stringifySearch,
    ...(history === undefined ? {} : { history }),
  });
}

declare module '@tanstack/react-router' {
  interface Register {
    router: ReturnType<typeof createAppRouter>;
  }
}
