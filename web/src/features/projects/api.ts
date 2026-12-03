// SPDX-License-Identifier: AGPL-3.0-or-later

import {
  keepPreviousData,
  queryOptions,
  useMutation,
  useQuery,
  useQueryClient,
} from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';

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
