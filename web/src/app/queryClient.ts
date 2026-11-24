// SPDX-License-Identifier: AGPL-3.0-or-later

import { MutationCache, QueryClient } from '@tanstack/react-query';
import { ApiError } from '../shared/api';

/**
 * The cache that holds all server data (architecture: Frontend, Data flow). Requests the server
 * refused aren't retried, since asking again changes nothing. A change refused because the
 * session has ended sends the user to sign in.
 */
export function createQueryClient(onSessionEnded: () => void): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: {
        retry: (failureCount, error) =>
          !(error instanceof ApiError && error.status < 500) && failureCount < 2,
      },
    },
    mutationCache: new MutationCache({
      onError: (error) => {
        if (error instanceof ApiError && error.code === 'auth.unauthenticated') {
          onSessionEnded();
        }
      },
    }),
  });
}
