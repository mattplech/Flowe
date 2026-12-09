// SPDX-License-Identifier: AGPL-3.0-or-later

import { queryOptions, useMutation, useQueryClient, type QueryClient } from '@tanstack/react-query';
import { useReauthentication } from '../auth';
import { api, unwrap, type components } from '../../shared/api';

export type InviteList = components['schemas']['InviteList'];
export type ActiveInvite = components['schemas']['ActiveInvite'];
export type UsedInvite = components['schemas']['UsedInvite'];
export type NewInviteLink = components['schemas']['NewInviteLink'];

/** Active and used invite links. Each load is recorded in the audit log (requirements §6.7). */
export const invitesQuery = queryOptions({
  queryKey: ['admin', 'invites'],
  queryFn: () => unwrap(api.GET('/api/v1/admin/invites')),
});

/** Cached invites are shown at once; the section then refreshes them in the background. */
export async function loadInvites(queryClient: QueryClient) {
  await queryClient.query({ ...invitesQuery, staleTime: 'static' });
}

/** Creating a link needs a recent re-authentication, which the user is asked for if needed (§6.4). */
export function useCreateInviteLink() {
  const queryClient = useQueryClient();
  const withReauthentication = useReauthentication();
  return useMutation({
    mutationFn: (expiresInDays: number) =>
      withReauthentication('Creating an invite link', () =>
        unwrap(api.POST('/api/v1/admin/invites', { body: { expiresInDays } })),
      ),
    onSuccess: () => queryClient.invalidateQueries({ queryKey: invitesQuery.queryKey }),
  });
}

export function useRevokeInviteLink() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (inviteLinkId: string) =>
      unwrap(
        api.DELETE('/api/v1/admin/invites/{inviteLinkId}', { params: { path: { inviteLinkId } } }),
      ),
    // Revoked, or used or revoked by someone else meanwhile: the list shows how things are.
    onSettled: () => queryClient.invalidateQueries({ queryKey: invitesQuery.queryKey }),
  });
}
