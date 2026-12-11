// SPDX-License-Identifier: AGPL-3.0-or-later

import {
  keepPreviousData,
  queryOptions,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';
import { useReauthentication } from '../auth';

export type ApiProjectSummary = components['schemas']['ProjectSummary'];
export type CreateProjectRequest = components['schemas']['CreateProject'];
export type ProjectKeyCheck = components['schemas']['ProjectKeyCheck'];

/** Every project the user is a member of, for the home page (requirements §13.8). */
export const projectsQuery = queryOptions({
  queryKey: ['projects'],
  queryFn: () => unwrap(api.GET('/api/v1/projects')),
});

export function useCreateProject() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (request: CreateProjectRequest) =>
      unwrap(api.POST('/api/v1/projects', { body: request })),
    onSuccess: (created) => {
      queryClient.setQueryData(projectsQuery.queryKey, (projects) =>
        projects === undefined ? undefined : [created, ...projects],
      );
      void queryClient.invalidateQueries({ queryKey: projectsQuery.queryKey });
    },
  });
}

/**
 * Checks a key the user typed, or asks for the first free key a name yields (requirements §7.1).
 * The server limits how many checks a user makes, so callers wait until the user pauses typing.
 */
export function useProjectKeyCheck(input: { key: string } | { name: string } | undefined) {
  return useQuery({
    queryKey: ['project-key-check', input],
    queryFn: () =>
      unwrap(
        api.GET('/api/v1/project-keys/availability', {
          params: { query: input ?? {} },
        }),
      ),
    enabled: input !== undefined,
    // The last answer stays while the next is checked, so a generated key doesn't flicker.
    placeholderData: keepPreviousData,
    retry: false,
    staleTime: 0,
    gcTime: 30_000,
  });
}

export type ProjectDetails = components['schemas']['ProjectDetails'];
export type ProjectChanges = components['schemas']['ProjectChanges'];
export type PermissionCode = components['schemas']['PermissionCode'];

/** Project details and the project settings both need these (requirements §7.1). */
export function projectDetailsQuery(projectKey: string) {
  return queryOptions({
    queryKey: ['project', projectKey.toUpperCase()],
    queryFn: () =>
      unwrap(api.GET('/api/v1/projects/{project}', { params: { path: { project: projectKey } } })),
  });
}

/**
 * Whether the user may open the project settings: their sections need ManageProject, except the
 * task tags of step 5, which need ManageTags (requirements §7.1). Until then, only ManageProject opens them.
 */
export function canOpenSettings(permissions: readonly PermissionCode[]): boolean {
  return permissions.includes('manageProject');
}

/** Saves the General section with the version it was opened on; a stale edit is a conflict (§9.1). */
export function useUpdateProject(projectKey: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (changes: ProjectChanges) =>
      unwrap(
        api.PATCH('/api/v1/projects/{project}', {
          params: { path: { project: projectKey } },
          body: changes,
        }),
      ),
    onSuccess: (project) => {
      queryClient.setQueryData(projectDetailsQuery(projectKey).queryKey, project);
      void queryClient.invalidateQueries({ queryKey: projectsQuery.queryKey });
    },
  });
}

/** Makes another member the Owner, after asking for the password when needed (requirements §6.4). */
export function useTransferOwnership(projectKey: string) {
  const queryClient = useQueryClient();
  const withReauthentication = useReauthentication();
  return useMutation({
    mutationFn: (userId: string) =>
      withReauthentication('Transferring the ownership', () =>
        unwrap(
          api.POST('/api/v1/projects/{project}/ownership', {
            params: { path: { project: projectKey } },
            body: { userId },
          }),
        ),
      ),
    onSuccess: () =>
      Promise.all([
        queryClient.invalidateQueries({ queryKey: projectDetailsQuery(projectKey).queryKey }),
        queryClient.invalidateQueries({ queryKey: projectsQuery.queryKey }),
      ]),
  });
}

/** Deletes the project for good, after asking for the password when needed (requirements §6.4). */
export function useDeleteProject(projectKey: string) {
  const queryClient = useQueryClient();
  const withReauthentication = useReauthentication();
  return useMutation({
    mutationFn: () =>
      withReauthentication('Deleting the project', () =>
        unwrap(
          api.DELETE('/api/v1/projects/{project}', { params: { path: { project: projectKey } } }),
        ),
      ),
    onSuccess: () => {
      queryClient.removeQueries({ queryKey: projectDetailsQuery(projectKey).queryKey });
      queryClient.setQueryData(projectsQuery.queryKey, (projects) =>
        projects?.filter((project) => project.key !== projectKey.toUpperCase()),
      );
    },
  });
}

/**
 * Stars or unstars a project for the signed-in user (requirements §13.8). The star changes at once
 * and goes back if the server refuses; changes are sent in the order they were made.
 */
export function useSetFavorite() {
  const queryClient = useQueryClient();
  const mutation = useMutation({
    scope: { id: 'favorites' },
    mutationFn: ({ projectKey, favorite }: { projectKey: string; favorite: boolean }) => {
      const params = { params: { path: { project: projectKey } } };
      return unwrap(
        favorite
          ? api.PUT('/api/v1/projects/{project}/favorite', params)
          : api.DELETE('/api/v1/projects/{project}/favorite', params),
      );
    },
  });
  const show = (projectKey: string, favorite: boolean) => {
    queryClient.setQueryData(projectsQuery.queryKey, (projects) =>
      projects?.map((project) =>
        project.key === projectKey.toUpperCase() ? { ...project, favorite } : project,
      ),
    );
  };
  /** `onRefused` lets a caller that shows the star elsewhere put it back too. */
  return (projectKey: string, favorite: boolean, onRefused?: () => void) => {
    show(projectKey, favorite);
    mutation.mutate(
      { projectKey, favorite },
      {
        onError: () => {
          show(projectKey, !favorite);
          onRefused?.();
        },
      },
    );
  };
}

/**
 * Records that the user opened the project's board, for "Pick up where you left off"
 * (requirements §13.8). The cached projects show it at once; a failure changes nothing visible.
 */
export function useRecordProjectOpened() {
  const queryClient = useQueryClient();
  const mutation = useMutation({
    mutationFn: (projectKey: string) =>
      unwrap(
        api.POST('/api/v1/projects/{project}/opened', {
          params: { path: { project: projectKey } },
        }),
      ),
  });
  return (projectKey: string) => {
    const openedAt = new Date().toISOString();
    queryClient.setQueryData(projectsQuery.queryKey, (projects) =>
      projects?.map((project) =>
        project.key === projectKey.toUpperCase() ? { ...project, lastOpenedAt: openedAt } : project,
      ),
    );
    mutation.mutate(projectKey);
  };
}
