// SPDX-License-Identifier: AGPL-3.0-or-later

import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';

export type TaskDetail = components['schemas']['TaskDetail'];
export type TaskSummary = components['schemas']['TaskSummary'];
export type NewTask = components['schemas']['NewTask'];
export type TaskChanges = components['schemas']['TaskChanges'];
export type Priority = components['schemas']['Priority'];
export type Person = components['schemas']['Person'];
/** A member of the task's project, from the board, who may or may not be assignable. */
export type ProjectMember = components['schemas']['MemberSummary'];
/** A tag of the project's tasks (requirements §8.6), not one of its project tags. */
export type TaskTag = components['schemas']['TagSummary'];
export type NewTag = components['schemas']['NewTag'];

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
    assignees: task.assignees.map((assignee) => assignee.id),
    tags: task.tags.map((tag) => tag.id),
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

/** Assigns a member (requirements §8.3); the answer is the task as it is now. */
export function useAddAssignee() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ taskKey, userId }: { taskKey: string; userId: string }) =>
      unwrap(
        api.PUT('/api/v1/tasks/{task}/assignees/{userId}', {
          params: { path: { task: taskKey, userId } },
        }),
      ),
    onSuccess: (task) => {
      queryClient.setQueryData(taskQuery(task.key).queryKey, task);
    },
  });
}

/**
 * Unassigns a member. The web app sends it only when the "Undo" popup has run out, and with
 * `keepalive` while the page unloads (ADR 0041).
 */
export function removeAssignee(taskKey: string, userId: string, keepalive: boolean) {
  return unwrap(
    api.DELETE('/api/v1/tasks/{task}/assignees/{userId}', {
      params: { path: { task: taskKey, userId } },
      keepalive,
    }),
  );
}

/** Adds one of the project's tags to a task (requirements §8.6); the answer is the task as it is now. */
export function useAddTag() {
  const queryClient = useQueryClient();
  return useMutation({
    mutationFn: ({ taskKey, tagId }: { taskKey: string; tagId: string }) =>
      unwrap(
        api.PUT('/api/v1/tasks/{task}/tags/{tagId}', {
          params: { path: { task: taskKey, tagId } },
        }),
      ),
    onSuccess: (task) => {
      queryClient.setQueryData(taskQuery(task.key).queryKey, task);
    },
  });
}

/**
 * Removes a tag from a task. The web app sends it only when the "Undo" popup has run out, and with
 * `keepalive` while the page unloads (ADR 0041).
 */
export function removeTag(taskKey: string, tagId: string, keepalive: boolean) {
  return unwrap(
    api.DELETE('/api/v1/tasks/{task}/tags/{tagId}', {
      params: { path: { task: taskKey, tagId } },
      keepalive,
    }),
  );
}

/** Creates a tag of the project's tasks, as the tag picker's "Create tag" does (requirements §8.6). */
export function createTag(projectKey: string, tag: NewTag) {
  return unwrap(
    api.POST('/api/v1/projects/{project}/tags', {
      params: { path: { project: projectKey } },
      body: tag,
    }),
  );
}

/**
 * Takes a tag out of the trash with its places on tasks, as the tag picker offers instead of
 * creating one with its name (requirements §8.6).
 */
export function restoreTag(projectKey: string, tagId: string) {
  return unwrap(
    api.POST('/api/v1/projects/{project}/tags/{tagId}/restore', {
      params: { path: { project: projectKey, tagId } },
    }),
  );
}

/** Moves a task to the trash; the board's "Undo" popup restores it (requirements §8.8). */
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
