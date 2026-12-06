// SPDX-License-Identifier: AGPL-3.0-or-later

import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';

export type TaskDetail = components['schemas']['TaskDetail'];
export type TaskSummary = components['schemas']['TaskSummary'];
export type NewTask = components['schemas']['NewTask'];
export type TaskChanges = components['schemas']['TaskChanges'];
export type Priority = components['schemas']['Priority'];

/** Task keys are uppercase like project keys, so `?task=web-42` and `?task=WEB-42` share one entry. */
export function taskQuery(taskKey: string) {
  const key = taskKey.toUpperCase();
  return queryOptions({
    queryKey: ['task', key],
    queryFn: () => unwrap(api.GET('/api/v1/tasks/{task}', { params: { path: { task: key } } })),
  });
}

/** The fields of a task that the board's summaries hold (requirements §14.5). */
export function summaryOf(task: TaskDetail): TaskSummary {
  return {
    id: task.id,
    key: task.key,
    columnId: task.columnId,
    orderKey: task.orderKey,
    title: task.title,
    descriptionPreview: task.descriptionPreview,
    priority: task.priority,
    dueAt: task.dueAt ?? null,
    createdAt: task.createdAt,
    updatedAt: task.updatedAt,
    completedAt: task.completedAt ?? null,
    revision: task.revision,
  };
}

/** Creates a task at the top of its column (requirements §8.3). */
export function useCreateTask(projectKey: string) {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (task: NewTask) =>
      unwrap(
        api.POST('/api/v1/projects/{project}/tasks', {
          params: { path: { project: projectKey } },
          body: task,
        }),
      ),
    onSuccess: (task) => {
      queryClient.setQueryData(taskQuery(task.key).queryKey, task);
    },
  });
}

/** Saves a task's fields with the version they were edited on (requirements §9.1). */
export function useUpdateTask() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ taskKey, changes }: { taskKey: string; changes: TaskChanges }) =>
      unwrap(
        api.PATCH('/api/v1/tasks/{task}', { params: { path: { task: taskKey } }, body: changes }),
      ),
    onSuccess: (task) => {
      queryClient.setQueryData(taskQuery(task.key).queryKey, task);
    },
  });
}

/** Deletes a task for good, until the trash exists (requirements §8.11). */
export function useDeleteTask() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: (taskKey: string) =>
      unwrap(api.DELETE('/api/v1/tasks/{task}', { params: { path: { task: taskKey } } })),
    onSuccess: (_result, taskKey) => {
      queryClient.removeQueries({ queryKey: taskQuery(taskKey).queryKey });
    },
  });
}
