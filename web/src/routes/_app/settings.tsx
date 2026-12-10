// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute, Outlet } from '@tanstack/react-router';
import { SettingsPage } from '../../features/settings';

/** The user's settings (requirements §13.3), from the user menu. */
export const Route = createFileRoute('/_app/settings')({
  component: () => (
    <SettingsPage>
      <Outlet />
    </SettingsPage>
  ),
});
