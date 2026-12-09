// SPDX-License-Identifier: AGPL-3.0-or-later

import { createContext, useContext } from 'react';
import { ApiError } from '../../shared/api';

/**
 * Runs a request that may need a recent re-authentication (requirements §6.4). When the server
 * answers `auth.reauthentication_required`, the user is asked for their password and the request
 * is sent again; when they cancel, it fails with {@link ReauthenticationCancelled}.
 *
 * @param action What needs the password, as the start of a sentence: "Creating an invite link".
 */
export type WithReauthentication = <T>(action: string, request: () => Promise<T>) => Promise<T>;

/** The user closed the "Confirm it's you" dialog: nothing to report, the action just didn't happen. */
export class ReauthenticationCancelled extends Error {
  constructor() {
    super('Re-authentication was cancelled.');
    this.name = 'ReauthenticationCancelled';
  }
}

export function isReauthenticationCancelled(error: unknown): boolean {
  return error instanceof ReauthenticationCancelled;
}

export function isReauthenticationRequired(error: unknown): boolean {
  return error instanceof ApiError && error.code === 'auth.reauthentication_required';
}

export const ReauthenticationContext = createContext<WithReauthentication | undefined>(undefined);

/** The function that asks for the password when a request needs it; inside the signed-in app only. */
export function useReauthentication(): WithReauthentication {
  const withReauthentication = useContext(ReauthenticationContext);
  if (withReauthentication === undefined) {
    throw new Error(
      'useReauthentication needs a ReauthenticationProvider, which the app shell provides.',
    );
  }
  return withReauthentication;
}
