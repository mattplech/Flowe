// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  Outlet,
  RouterProvider,
} from '@tanstack/react-router';
import { act, render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { ReactNode } from 'react';

/**
 * Renders a dialog at `/` of a router with a second page, `/elsewhere`, so that leaving the page
 * can be tried as the board does it (Vitest only). `leave` navigates there.
 */
export async function renderDialog(dialog: (leave: () => void) => ReactNode) {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  const history = createMemoryHistory({ initialEntries: ['/'] });
  const leave = () => {
    history.push('/elsewhere');
  };
  const root = createRootRoute({ component: () => <Outlet /> });
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({ getParentRoute: () => root, path: '/', component: () => dialog(leave) }),
      createRoute({
        getParentRoute: () => root,
        path: '/elsewhere',
        component: () => <p>Elsewhere</p>,
      }),
    ]),
    history,
  });
  await act(() => router.load());
  render(
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), queryClient };
}
