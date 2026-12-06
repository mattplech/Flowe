// SPDX-License-Identifier: AGPL-3.0-or-later

import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';

export type Board = components['schemas']['Board'];
export type BoardColumn = components['schemas']['BoardColumn'];
export type ColumnChanges = components['schemas']['ColumnChanges'];
export type Permission = components['schemas']['PermissionCode'];
export type BoardTask = components['schemas']['TaskSummary'];

/** Project keys are uppercase (requirements §7.1), so `/p/web` and `/p/WEB` share one cache entry. */
export function boardQuery(projectKey: string) {
  const key = projectKey.toUpperCase();
  return queryOptions({
    queryKey: ['board', key],
    queryFn: () =>
      unwrap(api.GET('/api/v1/projects/{project}/board', { params: { path: { project: key } } })),
  });
}

/** Columns in board order: by their ordering keys, compared code unit by code unit like the server (ADR 0008). */
export function inBoardOrder<T extends { orderKey: string }>(columns: readonly T[]): T[] {
  return [...columns].sort((left, right) =>
    left.orderKey < right.orderKey ? -1 : left.orderKey > right.orderKey ? 1 : 0,
  );
}

/** Tasks in manual order: by their ordering keys, compared like the server's (ADR 0008). */
export function inManualOrder<T extends { orderKey: string }>(tasks: readonly T[]): T[] {
  return inBoardOrder(tasks);
}

/**
 * Puts a task the server returned into the cached board, replacing the one it had, and recounts
 * the tasks of the project and of each column.
 */
export function withTask(board: Board, task: BoardTask): Board {
  return withTasks(board, [...board.tasks.filter((other) => other.id !== task.id), task]);
}

/** Takes a deleted task out of the cached board. */
export function withoutTask(board: Board, taskId: string): Board {
  return withTasks(
    board,
    board.tasks.filter((task) => task.id !== taskId),
  );
}

function withTasks(board: Board, tasks: BoardTask[]): Board {
  const counts = new Map<string, number>();
  for (const task of tasks) {
    counts.set(task.columnId, (counts.get(task.columnId) ?? 0) + 1);
  }
  return {
    ...board,
    project: { ...board.project, taskCount: tasks.length },
    columns: board.columns.map((column) =>
      column.taskCount === (counts.get(column.id) ?? 0)
        ? column
        : { ...column, taskCount: counts.get(column.id) ?? 0 },
    ),
    tasks,
  };
}

/** Puts a column the server returned into the cached board, in its place. */
function withColumn(board: Board, column: BoardColumn): Board {
  return {
    ...board,
    columns: inBoardOrder([...board.columns.filter((other) => other.id !== column.id), column]),
  };
}

export function useBoardCache(projectKey: string) {
  const queryClient = useQueryClient();
  const { queryKey } = boardQuery(projectKey);
  return {
    queryKey,
    queryClient,
    update: (change: (board: Board) => Board) => {
      queryClient.setQueryData(queryKey, (board) => (board === undefined ? board : change(board)));
    },
    refresh: () => queryClient.invalidateQueries({ queryKey }),
  };
}

/** "Add column" (requirements §8.2). */
export function useAddColumn(projectKey: string) {
  const cache = useBoardCache(projectKey);
  return useMutation({
    mutationFn: () =>
      unwrap(
        api.POST('/api/v1/projects/{project}/columns', {
          params: { path: { project: projectKey } },
        }),
      ),
    onSuccess: (column) => {
      cache.update((board) => withColumn(board, column));
    },
  });
}

/** Renames or recolors a column, sending the version the edit was made on (requirements §9.1). */
export function useUpdateColumn(projectKey: string) {
  const cache = useBoardCache(projectKey);
  return useMutation({
    mutationFn: ({ columnId, changes }: { columnId: string; changes: ColumnChanges }) =>
      unwrap(
        api.PATCH('/api/v1/projects/{project}/columns/{columnId}', {
          params: { path: { project: projectKey, columnId } },
          body: changes,
        }),
      ),
    onSuccess: (column) => {
      cache.update((board) => withColumn(board, column));
    },
  });
}

/** Where a column goes: right after one column, or else right before another (architecture: Ordering algorithm). */
export interface ColumnMove {
  columnId: string;
  after?: string | undefined;
  before?: string | undefined;
}

/**
 * Moves a column next to another. The move shows at once and is rolled back if the server refuses
 * it (requirements §8.5); moves never conflict with edits (requirements §9.1).
 */
export function useMoveColumn(projectKey: string) {
  const cache = useBoardCache(projectKey);
  return useMutation({
    mutationFn: ({ columnId, after, before }: ColumnMove) =>
      unwrap(
        api.POST('/api/v1/projects/{project}/columns/{columnId}/move', {
          params: { path: { project: projectKey, columnId } },
          body: { after: after ?? null, before: before ?? null },
        }),
      ),
    onMutate: async ({ columnId, after, before }) => {
      await cache.queryClient.cancelQueries({ queryKey: cache.queryKey });
      const previous = cache.queryClient.getQueryData(cache.queryKey);
      cache.update((board) => ({
        ...board,
        columns: moved(board.columns, columnId, after, before),
      }));
      return { previous };
    },
    onError: (_error, _move, context) => {
      if (context?.previous !== undefined) {
        cache.queryClient.setQueryData(cache.queryKey, context.previous);
      }
    },
    onSuccess: (column) => {
      cache.update((board) => withColumn(board, column));
    },
  });
}

/** Deletes a column for good, until the trash exists (requirements §8.11). */
export function useDeleteColumn(projectKey: string) {
  const cache = useBoardCache(projectKey);
  return useMutation({
    mutationFn: (columnId: string) =>
      unwrap(
        api.DELETE('/api/v1/projects/{project}/columns/{columnId}', {
          params: { path: { project: projectKey, columnId } },
        }),
      ),
    onSuccess: (_result, columnId) => {
      // The column's tasks are deleted with it (requirements §8.2).
      cache.update((board) => ({
        ...withTasks(
          board,
          board.tasks.filter((task) => task.columnId !== columnId),
        ),
        columns: board.columns.filter((column) => column.id !== columnId),
      }));
    },
  });
}

/** The columns with one moved next to another, as the server will place it (architecture: Ordering algorithm). */
export function moved<T extends { id: string }>(
  columns: readonly T[],
  columnId: string,
  after: string | undefined,
  before: string | undefined,
): T[] {
  const column = columns.find((candidate) => candidate.id === columnId);
  if (column === undefined) {
    return [...columns];
  }
  const others = columns.filter((candidate) => candidate !== column);
  const afterIndex = others.findIndex((candidate) => candidate.id === after);
  const beforeIndex = others.findIndex((candidate) => candidate.id === before);
  const target =
    afterIndex >= 0 ? afterIndex + 1 : beforeIndex >= 0 ? beforeIndex : others.length - 1;
  return [...others.slice(0, target), column, ...others.slice(target)];
}
