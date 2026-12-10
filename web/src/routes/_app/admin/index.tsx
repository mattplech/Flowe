// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute, redirect } from '@tanstack/react-router';

/** The admin area opens at its first section; Invites is the only one until step 8. */
export const Route = createFileRoute('/_app/admin/')({
  beforeLoad: () => {
    throw redirect({ to: '/admin/invites', replace: true });
  },
});
