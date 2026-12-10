// SPDX-License-Identifier: AGPL-3.0-or-later

import { queryOptions, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';
import { projectsQuery } from './api';

export type Member = components['schemas']['MemberSummary'];
export type PendingInvitation = components['schemas']['PendingInvitation'];
export type Invitee = components['schemas']['Invitee'];
export type OwnInvitation = components['schemas']['OwnInvitation'];
export type RoleName = components['schemas']['RoleName'];

/** The built-in roles, highest first (requirements §7.3). */
export const roleNames: readonly RoleName[] = ['owner', 'admin', 'member', 'viewer'];

export const roleLabels = {
  owner: 'Owner',
  admin: 'Admin',
  member: 'Member',
  viewer: 'Viewer',
} as const satisfies Record<RoleName, string>;

/** Higher ranks outrank lower ones: Owner > Admin > Member > Viewer (requirements §7.3). */
export function rankOf(role: RoleName): number {
  return roleNames.length - roleNames.indexOf(role);
}

/** The roles someone with this role may give, those ranked below their own (requirements §7.3). */
export function rolesBelow(role: RoleName): RoleName[] {
  return roleNames.filter((other) => rankOf(other) < rankOf(role));
}

/** Viewers can't be assigned to tasks (requirements §8.3). */
export function canBeAssigned(role: RoleName): boolean {
  return role !== 'viewer';
}

export function membersQuery(projectKey: string) {
  return queryOptions({
    queryKey: ['members', projectKey.toUpperCase()],
    queryFn: () =>
      unwrap(
        api.GET('/api/v1/projects/{project}/members', {
          params: { path: { project: projectKey } },
        }),
      ),
  });
}

/** Pending invitations, which only users with ManageMembers see (requirements §7.4). */
export function projectInvitationsQuery(projectKey: string) {
  return queryOptions({
    queryKey: ['project-invitations', projectKey.toUpperCase()],
    queryFn: () =>
      unwrap(
        api.GET('/api/v1/projects/{project}/invitations', {
          params: { path: { project: projectKey } },
        }),
      ),
  });
}

/** The signed-in user's pending invitations, for the home page and the navigation menu (§13.2, §13.8). */
export const ownInvitationsQuery = queryOptions({
  queryKey: ['own-invitations'],
  queryFn: () => unwrap(api.GET('/api/v1/me/invitations')),
});

/** Users to invite whose name contains the text; the server limits how many searches a user makes. */
export function useInviteeSearch(projectKey: string, text: string) {
  const trimmed = text.trim();
  return useQuery({
    queryKey: ['invitees', projectKey.toUpperCase(), trimmed],
    queryFn: () =>
      unwrap(
        api.GET('/api/v1/projects/{project}/invitees', {
          params: { path: { project: projectKey }, query: { text: trimmed } },
        }),
      ),
    enabled: trimmed !== '',
    retry: false,
    staleTime: 10_000,
  });
}

/**
 * Refreshes what a change of membership touches: the members, the pending invitations and, through
 * `onChanged`, the board that lists the members.
 */
function useMembershipRefresh(projectKey: string) {
  const queryClient = useQueryClient();
  return () => {
    void queryClient.invalidateQueries({ queryKey: membersQuery(projectKey).queryKey });
    void queryClient.invalidateQueries({ queryKey: projectInvitationsQuery(projectKey).queryKey });
    void queryClient.invalidateQueries({ queryKey: ['invitees', projectKey.toUpperCase()] });
  };
}

export function useInviteMember(projectKey: string) {
  const refresh = useMembershipRefresh(projectKey);
  return useMutation({
    mutationFn: ({ userId, role }: { userId: string; role: RoleName }) =>
      unwrap(
        api.POST('/api/v1/projects/{project}/invitations', {
          params: { path: { project: projectKey } },
          body: { userId, role },
        }),
      ),
    onSettled: refresh,
  });
}

export function useChangeInvitationRole(projectKey: string) {
  const refresh = useMembershipRefresh(projectKey);
  return useMutation({
    mutationFn: ({ invitationId, role }: { invitationId: string; role: RoleName }) =>
      unwrap(
        api.PATCH('/api/v1/projects/{project}/invitations/{invitationId}', {
          params: { path: { project: projectKey, invitationId } },
          body: { role },
        }),
      ),
    onSettled: refresh,
  });
}

export function useRevokeInvitation(projectKey: string) {
  const refresh = useMembershipRefresh(projectKey);
  return useMutation({
    mutationFn: (invitationId: string) =>
      unwrap(
        api.DELETE('/api/v1/projects/{project}/invitations/{invitationId}', {
          params: { path: { project: projectKey, invitationId } },
        }),
      ),
    onSettled: refresh,
  });
}

export function useChangeMemberRole(projectKey: string) {
  const refresh = useMembershipRefresh(projectKey);
  return useMutation({
    mutationFn: ({ userId, role }: { userId: string; role: RoleName }) =>
      unwrap(
        api.PATCH('/api/v1/projects/{project}/members/{userId}', {
          params: { path: { project: projectKey, userId } },
          body: { role },
        }),
      ),
    onSettled: refresh,
  });
}

export function useRemoveMember(projectKey: string) {
  const refresh = useMembershipRefresh(projectKey);
  return useMutation({
    mutationFn: (userId: string) =>
      unwrap(
        api.DELETE('/api/v1/projects/{project}/members/{userId}', {
          params: { path: { project: projectKey, userId } },
        }),
      ),
    onSettled: refresh,
  });
}

/** Leaving takes the project off the user's lists (requirements §7.4). */
export function useLeaveProject() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (projectKey: string) =>
      unwrap(
        api.POST('/api/v1/projects/{project}/leave', { params: { path: { project: projectKey } } }),
      ),
    onSuccess: (_result, projectKey) => {
      queryClient.setQueryData(projectsQuery.queryKey, (projects) =>
        projects?.filter((project) => project.key !== projectKey.toUpperCase()),
      );
      void queryClient.invalidateQueries({ queryKey: projectsQuery.queryKey });
    },
  });
}

/** Accepting adds the project to the user's lists at once (requirements §7.4). */
export function useAcceptInvitation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (invitationId: string) =>
      unwrap(
        api.POST('/api/v1/me/invitations/{invitationId}/accept', {
          params: { path: { invitationId } },
        }),
      ),
    onSuccess: (project, invitationId) => {
      queryClient.setQueryData(ownInvitationsQuery.queryKey, (invitations) =>
        invitations?.filter((invitation) => invitation.id !== invitationId),
      );
      queryClient.setQueryData(projectsQuery.queryKey, (projects) =>
        projects === undefined
          ? undefined
          : [project, ...projects.filter((other) => other.id !== project.id)],
      );
    },
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: ownInvitationsQuery.queryKey });
      void queryClient.invalidateQueries({ queryKey: projectsQuery.queryKey });
    },
  });
}

export function useDeclineInvitation() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (invitationId: string) =>
      unwrap(
        api.POST('/api/v1/me/invitations/{invitationId}/decline', {
          params: { path: { invitationId } },
        }),
      ),
    onSuccess: (_result, invitationId) => {
      queryClient.setQueryData(ownInvitationsQuery.queryKey, (invitations) =>
        invitations?.filter((invitation) => invitation.id !== invitationId),
      );
    },
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: ownInvitationsQuery.queryKey });
    },
  });
}
