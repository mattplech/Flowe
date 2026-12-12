// SPDX-License-Identifier: AGPL-3.0-or-later

import { queryOptions, useMutation, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { api, unwrap, type components } from '../../shared/api';
import { compareKeys, keyBetween } from '../../shared/lib';
import type { SortMode } from './sorting';

export type Board = components['schemas']['Board'];
export type BoardColumn = components['schemas']['BoardColumn'];
export type ColumnChanges = components['schemas']['ColumnChanges'];
export type Permission = components['schemas']['PermissionCode'];
export type BoardTask = components['schemas']['TaskSummary'];
export type BoardMember = components['schemas']['MemberSummary'];
export type BoardTag = components['schemas']['TagSummary'];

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
  return [...columns].sort((left, right) => compareKeys(left.orderKey, right.orderKey));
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

/** Puts a tag the server returned into the cached board, replacing the one it had or last. */
export function withTag(board: Board, tag: BoardTag): Board {
  return board.tags.some((other) => other.id === tag.id)
    ? { ...board, tags: board.tags.map((other) => (other.id === tag.id ? tag : other)) }
    : { ...board, tags: [...board.tags, tag] };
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

/** Where a task goes: into a column, right after one task, or else right before another (requirements §8.4). */
export interface TaskMove {
  taskId: string;
  columnId: string;
  after?: string | undefined;
  before?: string | undefined;
}

/**
 * The board with a task moved as the server will place it, shown until the server answers
 * (requirements §8.5): its ordering key lies between its new neighbours', or after the column's
 * last task when it has none, and moving into or out of the done column sets or clears "Completed
 * at" (requirements §8.2).
 */
export function withMovedTask(board: Board, move: TaskMove, now: Date): Board {
  const task = board.tasks.find((candidate) => candidate.id === move.taskId);
  const target = board.columns.find((column) => column.id === move.columnId);
  const source = board.columns.find((column) => column.id === task?.columnId);
  if (task === undefined || target === undefined || source === undefined) {
    return board;
  }
  const keyOf = (id: string | undefined) =>
    board.tasks.find((candidate) => candidate.id === id && candidate.columnId === target.id)
      ?.orderKey ?? null;
  // Without neighbours, the server puts the task at the bottom (architecture: Ordering algorithm).
  const last =
    move.after === undefined && move.before === undefined
      ? inManualOrder(
          board.tasks.filter((other) => other.columnId === target.id && other.id !== task.id),
        ).at(-1)?.id
      : move.after;
  let orderKey = task.orderKey;
  try {
    orderKey = keyBetween(keyOf(last), keyOf(move.before));
  } catch {
    // Keys the web app can't place between are left to the server's answer.
  }
  const changesColumn = target.id !== source.id;
  const time = now.toISOString();
  return withTask(board, {
    ...task,
    columnId: target.id,
    orderKey,
    updatedAt: changesColumn ? time : task.updatedAt,
    completedAt:
      changesColumn && target.isDone
        ? time
        : changesColumn && source.isDone
          ? null
          : (task.completedAt ?? null),
  });
}

/** A task's column and index there, in manual order; empty when it isn't on the board. */
function placeOf(board: Board, taskId: string): string {
  const task = board.tasks.find((candidate) => candidate.id === taskId);
  if (task === undefined) {
    return '';
  }
  const column = inManualOrder(board.tasks.filter((other) => other.columnId === task.columnId));
  return `${task.columnId}:${String(column.indexOf(task))}`;
}

/**
 * Moves tasks (requirements §8.4). A move shows at once and is rolled back if the server refuses
 * it, and the caller is told why (requirements §8.5). Moves on one board are queued, so they reach
 * the server in the order the user made them (architecture: Frontend); moves never conflict with
 * edits (requirements §9.1).
 */
export function useMoveTask(projectKey: string) {
  const cache = useBoardCache(projectKey);
  // The last move of each task: an answer to an earlier one doesn't undo a later move.
  const [latest] = useState(() => new Map<string, number>());
  const mutation = useMutation({
    scope: { id: `task-moves:${projectKey}` },
    mutationFn: ({ taskId, columnId, after, before }: TaskMove) =>
      unwrap(
        api.POST('/api/v1/tasks/{task}/move', {
          params: { path: { task: taskId } },
          body: { columnId, after: after ?? null, before: before ?? null },
        }),
      ),
  });
  return (move: TaskMove, onRefused: (error: unknown, task: BoardTask) => void) => {
    const previous = cache.queryClient
      .getQueryData(cache.queryKey)
      ?.tasks.find((task) => task.id === move.taskId);
    if (previous === undefined) {
      return;
    }
    const sequence = (latest.get(move.taskId) ?? 0) + 1;
    latest.set(move.taskId, sequence);
    void cache.queryClient.cancelQueries({ queryKey: cache.queryKey });
    cache.update((current) => withMovedTask(current, move, new Date()));
    mutation.mutateAsync(move).then(
      (task) => {
        if (latest.get(move.taskId) !== sequence) {
          return;
        }
        const current = cache.queryClient.getQueryData(cache.queryKey);
        if (current === undefined) {
          return;
        }
        const next = withTask(current, task);
        cache.queryClient.setQueryData(cache.queryKey, next);
        // The server placed it elsewhere than shown, e.g. beside a task that someone else moved
        // meanwhile, or it gave the column new keys: the board is loaded again.
        if (placeOf(next, task.id) !== placeOf(current, task.id)) {
          void cache.refresh();
        }
      },
      (error: unknown) => {
        if (latest.get(move.taskId) === sequence) {
          cache.update((current) => withTask(current, previous));
        }
        onRefused(error, previous);
      },
    );
  };
}

/** The user's sort mode of a column; manual unless they chose another (requirements §8.4). */
export function sortModeOf(board: Board, columnId: string): SortMode {
  return board.sortModes[columnId] ?? 'manual';
}

/**
 * Sets the user's sort mode of a column (requirements §8.4). It applies at once and goes back if
 * the server refuses, which the caller is told.
 */
export function useSetSortMode(projectKey: string) {
  const cache = useBoardCache(projectKey);
  const mutation = useMutation({
    scope: { id: `sort-modes:${projectKey}` },
    mutationFn: ({ columnId, mode }: { columnId: string; mode: SortMode }) =>
      unwrap(
        api.PUT('/api/v1/projects/{project}/columns/{columnId}/sort-mode', {
          params: { path: { project: projectKey, columnId } },
          body: { mode },
        }),
      ),
  });
  const show = (columnId: string, mode: SortMode) => {
    cache.update((board) => {
      // The manual order is the default, so a column in it is left out (as the server does).
      const others = Object.fromEntries(
        Object.entries(board.sortModes).filter(([id]) => id !== columnId),
      );
      return { ...board, sortModes: mode === 'manual' ? others : { ...others, [columnId]: mode } };
    });
  };
  return (columnId: string, mode: SortMode, onRefused: (error: unknown) => void) => {
    const board = cache.queryClient.getQueryData(cache.queryKey);
    if (board === undefined) {
      return;
    }
    const previous = sortModeOf(board, columnId);
    show(columnId, mode);
    mutation.mutate(
      { columnId, mode },
      {
        onError: (error) => {
          show(columnId, previous);
          onRefused(error);
        },
      },
    );
  };
}

/** Shows the project starred or not on its board; the projects feature saves it (requirements §13.8). */
export function withFavorite(board: Board, favorite: boolean): Board {
  return { ...board, project: { ...board.project, favorite } };
}

/**
 * Moves a column with its tasks to the trash (requirements §8.2, §8.8): both leave the board, and
 * the "Undo" popup the caller shows restores them.
 */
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
      // The column's tasks go to the trash with it (requirements §8.2).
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

/** Takes a column out of the trash with the tasks deleted together with it, as "Undo" and the trash view do (requirements §8.8). */
export function restoreColumn(projectKey: string, columnId: string) {
  return unwrap(
    api.POST('/api/v1/projects/{project}/columns/{columnId}/restore', {
      params: { path: { project: projectKey, columnId } },
    }),
  );
}

/**
 * Takes a task out of the trash (requirements §8.8): to its own place, or to the bottom of another
 * column on the board, whose ID `columnId` gives.
 */
export function restoreTask(taskKey: string, columnId?: string) {
  return unwrap(
    api.POST('/api/v1/tasks/{task}/restore', {
      params: { path: { task: taskKey } },
      body: { columnId: columnId ?? null },
    }),
  );
}

/** Takes a tag out of the trash, with its places on tasks (requirements §8.6). */
export function restoreTag(projectKey: string, tagId: string) {
  return unwrap(
    api.POST('/api/v1/projects/{project}/tags/{tagId}/restore', {
      params: { path: { project: projectKey, tagId } },
    }),
  );
}
