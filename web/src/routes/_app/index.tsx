// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { HomePage, loadHomePage } from '../../features/projects';

export const Route = createFileRoute('/_app/')({
  loader: ({ context }) => loadHomePage(context.queryClient),
  component: HomePage,
});
