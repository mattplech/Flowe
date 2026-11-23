// SPDX-License-Identifier: AGPL-3.0-or-later

import { createRootRoute, Outlet } from '@tanstack/react-router';

export const Route = createRootRoute({ component: RootLayout });

function RootLayout() {
  return <Outlet />;
}
