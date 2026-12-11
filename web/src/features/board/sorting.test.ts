// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { sortedIndex, sortTasks, type SortableTask } from './sorting';

function task(id: string, fields: Partial<SortableTask> = {}): SortableTask & { id: string } {
  return {
    id,
    orderKey: `a${id}`,
    title: `Task ${id}`,
    priority: 'normal',
    dueAt: null,
    createdAt: '2026-12-01T10:00:00+01:00',
    updatedAt: '2026-12-01T10:00:00+01:00',
    ...fields,
  };
}

const ids = (tasks: readonly { id: string }[]) => tasks.map((each) => each.id);

describe('sortTasks', () => {
  it('keeps the manual order in manual mode', () => {
    const tasks = [task('2'), task('1')];
    expect(ids(sortTasks(tasks, 'manual'))).toEqual(['2', '1']);
  });

  it('sorts titles naturally, ignoring case and accents', () => {
    const tasks = [
      task('1', { title: 'item 10' }),
      task('2', { title: 'Item 9' }),
      task('3', { title: 'Écran' }),
    ];
    expect(ids(sortTasks(tasks, 'titleAscending'))).toEqual(['3', '2', '1']);
    expect(ids(sortTasks(tasks, 'titleDescending'))).toEqual(['1', '2', '3']);
  });

  it('compares times as instants, whatever their offsets', () => {
    const tasks = [
      task('1', { createdAt: '2026-12-01T10:00:00+01:00' }),
      task('2', { createdAt: '2026-12-01T09:30:00Z' }),
    ];
    expect(ids(sortTasks(tasks, 'newestFirst'))).toEqual(['2', '1']);
    expect(ids(sortTasks(tasks, 'oldestFirst'))).toEqual(['1', '2']);
  });

  it('puts the most recently updated first', () => {
    const tasks = [task('1'), task('2', { updatedAt: '2026-12-02T08:00:00+01:00' })];
    expect(ids(sortTasks(tasks, 'recentlyUpdated'))).toEqual(['2', '1']);
  });

  it('puts the soonest due date first and tasks without one last', () => {
    const tasks = [
      task('1'),
      task('2', { dueAt: '2026-12-20T12:00:00+01:00' }),
      task('3', { dueAt: '2026-12-10T12:00:00+01:00' }),
    ];
    expect(ids(sortTasks(tasks, 'dueDate'))).toEqual(['3', '2', '1']);
  });

  it('puts Critical first', () => {
    const tasks = [
      task('1', { priority: 'low' }),
      task('2', { priority: 'critical' }),
      task('3', { priority: 'high' }),
    ];
    expect(ids(sortTasks(tasks, 'priority'))).toEqual(['2', '3', '1']);
  });

  it('falls back to the manual order on ties, compared like the server', () => {
    const tasks = [
      task('1', { orderKey: 'a1' }),
      task('2', { orderKey: 'Zz' }),
      task('3', { orderKey: 'a0' }),
    ];
    expect(ids(sortTasks(tasks, 'priority'))).toEqual(['2', '3', '1']);
  });
});

describe('sortedIndex', () => {
  it('places a dropped task after the tasks the mode can not tell it from', () => {
    const others = sortTasks(
      [
        task('1', { priority: 'high' }),
        task('2', { priority: 'normal' }),
        task('3', { priority: 'low' }),
      ],
      'priority',
    );
    expect(sortedIndex(others, task('9', { priority: 'normal' }), 'priority')).toBe(2);
    expect(sortedIndex(others, task('9', { priority: 'critical' }), 'priority')).toBe(0);
    expect(sortedIndex(others, task('9', { priority: 'low' }), 'priority')).toBe(3);
  });

  it('places it at the bottom in manual mode', () => {
    expect(sortedIndex([task('1'), task('2')], task('9'), 'manual')).toBe(2);
  });
});
