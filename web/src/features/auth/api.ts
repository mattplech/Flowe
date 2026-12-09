// SPDX-License-Identifier: AGPL-3.0-or-later

import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { api, setCsrfToken, unwrap, type components } from '../../shared/api';

export type SystemStatus = components['schemas']['SystemStatus'];
export type CurrentSession = components['schemas']['CurrentSession'];
export type CompleteSetupRequest = components['schemas']['CompleteSetup'];
export type SignInRequest = components['schemas']['SignIn'];
export type RegisterRequest = components['schemas']['Register'];
export type SystemPermission = components['schemas']['SystemPermissionCode'];

export const systemStatusQuery = queryOptions({
  queryKey: ['system-status'],
  queryFn: () => unwrap(api.GET('/api/v1/system/status')),
});

/** The signed-in user. Loading it also keeps the session's CSRF token, in memory only (ADR 0010). */
export const sessionQuery = queryOptions({
  queryKey: ['session'],
  queryFn: async () => {
    const session = await unwrap(api.GET('/api/v1/session'));
    setCsrfToken(session.csrfToken);
    return session;
  },
  staleTime: Infinity,
  retry: false,
});

export function useCompleteSetup() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (request: CompleteSetupRequest) =>
      unwrap(api.POST('/api/v1/setup', { body: request })),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: systemStatusQuery.queryKey }),
  });
}

export function useSignIn() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (request: SignInRequest) =>
      unwrap(api.POST('/api/v1/auth/sign-in', { body: request })),
    // The next page loads the new session, with its CSRF token.
    onSuccess: () => {
      queryClient.removeQueries({ queryKey: sessionQuery.queryKey });
    },
  });
}

/**
 * Whether an invite link can still be used. The token goes in the body, never in an address
 * (ADR 0029). Checking never uses the link up.
 */
export function useCheckInviteLink() {
  return useMutation({
    mutationFn: async (token: string) =>
      (await unwrap(api.POST('/api/v1/registration/invite-check', { body: { token } }))).usable,
  });
}

export function useRegister() {
  return useMutation({
    mutationFn: (request: RegisterRequest) =>
      unwrap(api.POST('/api/v1/registration', { body: request })),
  });
}

/** Confirms the user's identity with the password, for sensitive actions in the next 15 minutes. */
export function useReauthenticate() {
  return useMutation({
    mutationFn: (password: string) =>
      unwrap(api.POST('/api/v1/session/reauthenticate', { body: { password } })),
  });
}

export function useSignOut() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: () => unwrap(api.DELETE('/api/v1/session')),
    // Nothing of the signed-in user stays behind in memory.
    onSuccess: () => {
      setCsrfToken(undefined);
      queryClient.removeQueries({ queryKey: sessionQuery.queryKey });
    },
  });
}
