// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute, redirect } from '@tanstack/react-router';

/** The settings open at their first section, Profile. */
export const Route = createFileRoute('/_app/settings/')({
  beforeLoad: () => {
    throw redirect({ to: '/settings/profile', replace: true });
  },
});
