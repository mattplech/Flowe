// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute, Outlet } from '@tanstack/react-router';
import { AdminPage } from '../../features/admin';
import { requireSystemPermission } from '../../features/auth';

/** The admin area, for users with at least one system permission (requirements §6.8). */
export const Route = createFileRoute('/_app/admin')({
  beforeLoad: ({ context }) => requireSystemPermission(context.queryClient, 'any'),
  component: () => (
    <AdminPage>
      <Outlet />
    </AdminPage>
  ),
});
