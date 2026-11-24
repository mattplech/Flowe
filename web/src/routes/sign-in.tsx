// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { requireSignedOut, SignInPage } from '../features/auth';

interface SignInSearch {
  returnUrl?: string;
  username?: string;
}

export const Route = createFileRoute('/sign-in')({
  validateSearch: (search: Record<string, unknown>): SignInSearch => ({
    ...(typeof search.returnUrl === 'string' ? { returnUrl: search.returnUrl } : {}),
    ...(typeof search.username === 'string' ? { username: search.username } : {}),
  }),
  beforeLoad: ({ context, search }) => requireSignedOut(context.queryClient, search.returnUrl),
  component: function SignInRoute() {
    const { returnUrl, username } = Route.useSearch();
    return <SignInPage returnUrl={returnUrl} username={username} />;
  },
});
