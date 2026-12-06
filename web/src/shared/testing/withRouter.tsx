// SPDX-License-Identifier: AGPL-3.0-or-later

import {
  createMemoryHistory,
  createRootRoute,
  createRouter,
  RouterProvider,
} from '@tanstack/react-router';
import { act, render } from '@testing-library/react';
import type { ReactNode } from 'react';

/**
 * Renders a component inside a router of its own, at `/`, so its links work as in the app
 * (Vitest only). The router has no other routes; links only need to render their addresses.
 */
export async function renderWithRouter(ui: ReactNode) {
  const router = createRouter({
    routeTree: createRootRoute({ component: () => ui }),
    history: createMemoryHistory({ initialEntries: ['/'] }),
  });
  await act(() => router.load());
  return render(<RouterProvider router={router} />);
}
