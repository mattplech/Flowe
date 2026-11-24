// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { requireSetupRequired, SetupPage } from '../features/auth';

export const Route = createFileRoute('/setup')({
  beforeLoad: ({ context }) => requireSetupRequired(context.queryClient),
  component: SetupPage,
});
