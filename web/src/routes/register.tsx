// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { RegisterPage, requireSignedOut } from '../features/auth';

export const Route = createFileRoute('/register')({
  beforeLoad: ({ context }) => requireSignedOut(context.queryClient, undefined),
  component: RegisterPage,
});
