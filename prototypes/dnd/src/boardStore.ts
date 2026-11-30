// SPDX-License-Identifier: AGPL-3.0-or-later

import { create } from 'zustand';
import type { Column, Task } from './data.ts';
import { moveBetween } from './placement.ts';

// Board data. In the app this is the TanStack Query cache (architecture: Frontend); here a store
// with the same shape of subscriptions: each card reads its own task and each column its own
// list of task IDs, and a move replaces only the lists it changes.

interface BoardState {
  tasks: Record<string, Task>;
  columns: Record<string, Column>;
  columnOrder: string[];
}

export const useBoard = create<BoardState>(() => ({ tasks: {}, columns: {}, columnOrder: [] }));

export function loadBoard(tasks: Record<string, Task>, columns: Column[]): void {
  useBoard.setState({
    tasks,
    columns: Object.fromEntries(columns.map((column) => [column.id, column])),
    columnOrder: columns.map((column) => column.id),
  });
}

export function columnOf(taskId: string): Column | undefined {
  return Object.values(useBoard.getState().columns).find((column) =>
    column.taskIds.includes(taskId),
  );
}

export function moveTask(taskId: string, toColumnId: string, index: number): void {
  const { columns } = useBoard.getState();
  const from = columnOf(taskId);
  const to = columns[toColumnId];
  if (!from || !to) return;
  const same = from.id === to.id;
  const result = moveBetween(from.taskIds, same ? null : to.taskIds, taskId, index);
  useBoard.setState({
    columns: {
      ...columns,
      [from.id]: { ...from, taskIds: result.from },
      [to.id]: { ...to, taskIds: same ? result.from : result.to },
    },
  });
}
