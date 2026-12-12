// SPDX-License-Identifier: AGPL-3.0-or-later

import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';
import { projectDetailsQuery, projectsQuery } from './api';

/** A tag of the project's tasks (requirements §8.6), not one of its project tags. */
export type TaskTag = components['schemas']['TagSummary'];
export type ProjectTag = components['schemas']['ProjectTagSummary'];

/** The fields a tag or project tag is created or edited with. */
export interface TagValues {
  name: string;
  color: TaskTag['color'];
}

/** The tags of the project's tasks, for the project settings (requirements §8.6). */
export function tagsQuery(projectKey: string) {
  return queryOptions({
    queryKey: ['tags', projectKey.toUpperCase()],
    queryFn: () =>
      unwrap(
        api.GET('/api/v1/projects/{project}/tags', { params: { path: { project: projectKey } } }),
      ),
  });
}

/** Creates, edits and deletes the tags of the project's tasks (ManageTags); each refreshes the list. */
export function useTaskTagChanges(projectKey: string) {
  const queryClient = useQueryClient();
  const refresh = () => queryClient.invalidateQueries({ queryKey: tagsQuery(projectKey).queryKey });
  const path = { params: { path: { project: projectKey } } };
  return {
    create: useMutation({
      mutationFn: (tag: TagValues) =>
        unwrap(api.POST('/api/v1/projects/{project}/tags', { ...path, body: tag })),
      onSuccess: refresh,
    }),
    update: useMutation({
      mutationFn: ({
        id,
        changes,
      }: {
        id: string;
        changes: Partial<TagValues> & { version: number };
      }) =>
        unwrap(
          api.PATCH('/api/v1/projects/{project}/tags/{tagId}', {
            params: { path: { project: projectKey, tagId: id } },
            body: changes,
          }),
        ),
      onSuccess: refresh,
    }),
    /** Moves a tag to the trash, which hides it from every task; "Undo" restores it (requirements §8.8). */
    remove: useMutation({
      mutationFn: (id: string) =>
        unwrap(
          api.DELETE('/api/v1/projects/{project}/tags/{tagId}', {
            params: { path: { project: projectKey, tagId: id } },
          }),
        ),
      onSuccess: refresh,
    }),
    /** Takes a tag out of the trash with its places on tasks (requirements §8.6). */
    restore: useMutation({
      mutationFn: (id: string) =>
        unwrap(
          api.POST('/api/v1/projects/{project}/tags/{tagId}/restore', {
            params: { path: { project: projectKey, tagId: id } },
          }),
        ),
      onSettled: refresh,
    }),
  };
}

/** Creates and edits the project's own tags (ManageProject); each refreshes the project and the home page. */
export function useProjectTagChanges(projectKey: string) {
  const queryClient = useQueryClient();
  const refresh = () => refreshProjectTags(queryClient, projectKey);
  return {
    create: useMutation({
      mutationFn: (tag: TagValues) =>
        unwrap(
          api.POST('/api/v1/projects/{project}/project-tags', {
            params: { path: { project: projectKey } },
            body: tag,
          }),
        ),
      onSuccess: refresh,
    }),
    update: useMutation({
      mutationFn: ({
        id,
        changes,
      }: {
        id: string;
        changes: Partial<TagValues> & { version: number };
      }) =>
        unwrap(
          api.PATCH('/api/v1/projects/{project}/project-tags/{tagId}', {
            params: { path: { project: projectKey, tagId: id } },
            body: changes,
          }),
        ),
      onSuccess: refresh,
    }),
  };
}

/**
 * Deletes a project tag for good. The web app sends it only when the "Undo" popup has run out, and
 * with `keepalive` while the page unloads (requirements §7.1).
 */
export async function deleteProjectTag(
  queryClient: ReturnType<typeof useQueryClient>,
  projectKey: string,
  tagId: string,
  keepalive: boolean,
) {
  await unwrap(
    api.DELETE('/api/v1/projects/{project}/project-tags/{tagId}', {
      params: { path: { project: projectKey, tagId } },
      keepalive,
    }),
  );
  await refreshProjectTags(queryClient, projectKey);
}

function refreshProjectTags(queryClient: ReturnType<typeof useQueryClient>, projectKey: string) {
  return Promise.all([
    queryClient.invalidateQueries({ queryKey: projectDetailsQuery(projectKey).queryKey }),
    queryClient.invalidateQueries({ queryKey: projectsQuery.queryKey }),
  ]);
}
