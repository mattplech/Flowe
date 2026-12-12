// SPDX-License-Identifier: AGPL-3.0-or-later

import type { components } from '../../shared/api';
import { compareKeys } from '../../shared/lib';

export type SortMode = components['schemas']['SortMode'];

/** What sorting needs of a task: the fields the modes sort by, and its place in the manual order. */
export interface SortableTask {
  orderKey: string;
  title: string;
  priority: components['schemas']['Priority'];
  dueAt?: string | null | undefined;
  createdAt: string;
  updatedAt: string;
}

/** The sort menu's modes, in its order, with their names there (requirements §8.4). */
export const sortModeOptions: readonly { mode: SortMode; label: string }[] = [
  { mode: 'manual', label: 'Manual' },
  { mode: 'titleAscending', label: 'Title A–Z' },
  { mode: 'titleDescending', label: 'Title Z–A' },
  { mode: 'newestFirst', label: 'Newest first' },
  { mode: 'oldestFirst', label: 'Oldest first' },
  { mode: 'recentlyUpdated', label: 'Recently updated' },
  { mode: 'dueDate', label: 'Due date' },
  { mode: 'priority', label: 'Priority' },
];

/** The note below a sorted column's "New task", which says how it is sorted. */
export const sortNotes: Record<Exclude<SortMode, 'manual'>, string> = {
  titleAscending: 'Sorted by title, A–Z',
  titleDescending: 'Sorted by title, Z–A',
  newestFirst: 'Sorted newest first',
  oldestFirst: 'Sorted oldest first',
  recentlyUpdated: 'Sorted by last update',
  dueDate: 'Sorted by due date',
  priority: 'Sorted by priority',
};

const collator = new Intl.Collator(undefined, { sensitivity: 'base', numeric: true });

const priorityRank: Record<SortableTask['priority'], number> = {
  critical: 0,
  high: 1,
  normal: 2,
  low: 3,
};

/** Instants compared as instants: the server writes the user's offset, which changes with summer time. */
function time(value: string): number {
  return Date.parse(value);
}

/** How the mode orders two tasks on its own, before the manual order breaks ties. */
function compareBy(mode: Exclude<SortMode, 'manual'>, first: SortableTask, second: SortableTask) {
  switch (mode) {
    case 'titleAscending':
      return collator.compare(first.title, second.title);
    case 'titleDescending':
      return collator.compare(second.title, first.title);
    case 'newestFirst':
      return time(second.createdAt) - time(first.createdAt);
    case 'oldestFirst':
      return time(first.createdAt) - time(second.createdAt);
    case 'recentlyUpdated':
      return time(second.updatedAt) - time(first.updatedAt);
    case 'dueDate':
      // Tasks without a due date come last.
      return first.dueAt == null
        ? second.dueAt == null
          ? 0
          : 1
        : second.dueAt == null
          ? -1
          : time(first.dueAt) - time(second.dueAt);
    case 'priority':
      return priorityRank[first.priority] - priorityRank[second.priority];
  }
}

/**
 * A column's tasks in the user's sort mode (requirements §8.4). Ties fall back to the manual
 * order, so the order is always the same for the same tasks.
 */
export function sortTasks<T extends SortableTask>(tasks: readonly T[], mode: SortMode): T[] {
  if (mode === 'manual') {
    return [...tasks];
  }
  return tasks.toSorted(
    (first, second) =>
      compareBy(mode, first, second) || compareKeys(first.orderKey, second.orderKey),
  );
}

/**
 * Where a task dropped into a sorted column lands among its `others`, which are sorted already: a
 * dropped task goes to the bottom of the manual order (requirements §8.4), so it comes after every
 * task the mode can't tell it from.
 */
export function sortedIndex(others: readonly SortableTask[], task: SortableTask, mode: SortMode) {
  if (mode === 'manual') {
    return others.length;
  }
  return others.filter((other) => compareBy(mode, other, task) <= 0).length;
}
