// SPDX-License-Identifier: AGPL-3.0-or-later

import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';
import { boardQuery, restoreColumn, restoreTag, restoreTask } from './api';

export type Trash = components['schemas']['TrashContents'];
export type TrashColumn = components['schemas']['TrashColumn'];
export type TrashTask = components['schemas']['TrashTask'];
export type TrashTag = components['schemas']['TrashTag'];
export type Deletion = components['schemas']['Deletion'];

/**
 * A project's trash, as the trash view shows it (requirements §8.8): only what the user may see
 * there. Like the board, it isn't paginated.
 */
export function trashQuery(projectKey: string) {
  const key = projectKey.toUpperCase();
  return queryOptions({
    queryKey: ['trash', key],
    queryFn: () =>
      unwrap(api.GET('/api/v1/projects/{project}/trash', { params: { path: { project: key } } })),
  });
}

/**
 * Restores and deletes permanently from the trash view. Each change loads the trash and the board
 * again, since a restored column brings its tasks back and permanent deletion changes the counts.
 */
export function useTrashChanges(projectKey: string) {
  const queryClient = useQueryClient();
  const refresh = () =>
    Promise.all([
      queryClient.invalidateQueries({ queryKey: trashQuery(projectKey).queryKey }),
      queryClient.invalidateQueries({ queryKey: boardQuery(projectKey).queryKey }),
    ]);
  const path = { params: { path: { project: projectKey } } };
  return {
    restoreTask: useMutation({
      mutationFn: ({ taskKey, columnId }: { taskKey: string; columnId?: string | undefined }) =>
        restoreTask(taskKey, columnId),
      onSettled: refresh,
    }),
    restoreColumn: useMutation({
      mutationFn: (columnId: string) => restoreColumn(projectKey, columnId),
      onSettled: refresh,
    }),
    restoreTag: useMutation({
      mutationFn: (tagId: string) => restoreTag(projectKey, tagId),
      onSettled: refresh,
    }),
    purgeTask: useMutation({
      mutationFn: (taskKey: string) =>
        unwrap(api.DELETE('/api/v1/tasks/{task}/trash', { params: { path: { task: taskKey } } })),
      onSettled: refresh,
    }),
    purgeColumn: useMutation({
      mutationFn: (columnId: string) =>
        unwrap(
          api.DELETE('/api/v1/projects/{project}/columns/{columnId}/trash', {
            params: { path: { project: projectKey, columnId } },
          }),
        ),
      onSettled: refresh,
    }),
    purgeTag: useMutation({
      mutationFn: (tagId: string) =>
        unwrap(
          api.DELETE('/api/v1/projects/{project}/tags/{tagId}/trash', {
            params: { path: { project: projectKey, tagId } },
          }),
        ),
      onSettled: refresh,
    }),
    empty: useMutation({
      mutationFn: () => unwrap(api.DELETE('/api/v1/projects/{project}/trash', path)),
      onSettled: refresh,
    }),
  };
}

/**
 * Whether the user sees anything in the trash: tasks with DeleteTask, columns with ManageColumns,
 * tags with ManageTags (requirements §8.8). Without any of them, the board shows no Trash button.
 */
export function canSeeTrash(permissions: readonly string[]): boolean {
  return ['deleteTask', 'manageColumns', 'manageTags'].some((permission) =>
    permissions.includes(permission),
  );
}
