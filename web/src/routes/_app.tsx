// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute, Outlet } from '@tanstack/react-router';
import { requireSignedIn } from '../features/auth';
import { AppShell } from '../features/shell';

/** Every page of the signed-in app, inside the app shell. */
export const Route = createFileRoute('/_app')({
  beforeLoad: ({ context, location }) => requireSignedIn(context.queryClient, location.href),
  component: () => (
    <AppShell>
      <Outlet />
    </AppShell>
  ),
});
