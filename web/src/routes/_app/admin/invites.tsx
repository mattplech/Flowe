// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { InvitesSection, loadInvites } from '../../../features/admin';
import { requireSystemPermission } from '../../../features/auth';

export const Route = createFileRoute('/_app/admin/invites')({
  beforeLoad: ({ context }) => requireSystemPermission(context.queryClient, 'manageInvites'),
  loader: ({ context }) => loadInvites(context.queryClient),
  component: InvitesSection,
});
