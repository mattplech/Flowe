// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { sessionQuery } from '../auth';

/** A placeholder until projects arrive with the first demo. */
export function StartPage() {
  const { user } = useSuspenseQuery(sessionQuery).data;
  return (
    <>
      <h1>
        Welcome, <bdi>{user.displayName}</bdi>
      </h1>
      <p>You’re signed in. Your projects will appear here.</p>
    </>
  );
}
