// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { inBoardOrder, moved, withMovedTask, type Board, type BoardTask } from './api';

const columns = [{ id: 'a' }, { id: 'b' }, { id: 'c' }, { id: 'done' }];

function ids(list: readonly { id: string }[]) {
  return list.map((column) => column.id);
}

describe('placing a moved column the way the server will', () => {
  it('puts it right after the column it follows', () => {
    expect(ids(moved(columns, 'a', 'b', undefined))).toEqual(['b', 'a', 'c', 'done']);
  });

  it('puts it right before a column when no column to follow is given', () => {
    expect(ids(moved(columns, 'c', undefined, 'a'))).toEqual(['c', 'a', 'b', 'done']);
  });

  it('puts it last before the done column when neither neighbour is there any more', () => {
    expect(ids(moved(columns, 'a', 'gone', 'gone too'))).toEqual(['b', 'c', 'a', 'done']);
  });
});

describe('board order', () => {
  it('compares ordering keys code unit by code unit, like the server', () => {
    const sorted = inBoardOrder([{ orderKey: 'a0' }, { orderKey: 'Zz' }, { orderKey: 'a0V' }]);

    expect(sorted.map((column) => column.orderKey)).toEqual(['Zz', 'a0', 'a0V']);
  });
});

function boardTask(id: string, columnId: string, orderKey: string): BoardTask {
  return {
    id,
    key: `WEB-${id}`,
    columnId,
    orderKey,
    title: id,
    descriptionPreview: '',
    priority: 'normal',
    dueAt: null,
    createdAt: '2026-12-01T09:00:00Z',
    updatedAt: '2026-12-01T09:00:00Z',
    completedAt: null,
    assignees: [],
    tags: [],
    revision: 1,
  };
}

function board(tasks: BoardTask[]): Board {
  const column = (id: string, isDone = false) => ({
    id,
    name: id,
    color: 'slate' as const,
    isDone,
    orderKey: `a${id}`,
    taskCount: tasks.filter((task) => task.columnId === id).length,
    version: 1,
    revision: 1,
  });
  return {
    project: {
      id: 'p',
      key: 'WEB',
      name: 'Web',
      description: '',
      color: 'blue',
      taskCount: tasks.length,
      memberCount: 1,
      lastChangedAt: '2026-12-01T09:00:00Z',
      version: 1,
      favorite: false,
    },
    columns: [column('todo'), column('doing'), column('done', true)],
    tasks,
    tags: [],
    members: [],
    permissions: ['view', 'updateTask'],
    sortModes: {},
  };
}

describe('showing a move before the server answers', () => {
  const now = new Date('2026-12-05T10:00:00Z');

  it('gives the task a key between its new neighbours and recounts the columns', () => {
    const before = board([
      boardTask('1', 'todo', 'a0'),
      boardTask('2', 'doing', 'a0'),
      boardTask('3', 'doing', 'a1'),
    ]);

    const after = withMovedTask(
      before,
      { taskId: '1', columnId: 'doing', after: '2', before: '3' },
      now,
    );

    const moved = after.tasks.find((task) => task.id === '1');
    expect(moved?.columnId).toBe('doing');
    expect(moved?.orderKey).toBe('a0V');
    expect(moved?.updatedAt).toBe(now.toISOString());
    expect(after.columns.map((column) => column.taskCount)).toEqual([0, 3, 0]);
  });

  it('puts a task moved without neighbours at the bottom, as into a sorted column', () => {
    const before = board([
      boardTask('1', 'todo', 'a0'),
      boardTask('2', 'doing', 'a0'),
      boardTask('3', 'doing', 'a1'),
    ]);

    const after = withMovedTask(before, { taskId: '1', columnId: 'doing' }, now);

    expect(after.tasks.find((task) => task.id === '1')?.orderKey).toBe('a2');
  });

  it('keeps the update time when the task is only reordered within its column', () => {
    const before = board([boardTask('1', 'todo', 'a0'), boardTask('2', 'todo', 'a1')]);

    const after = withMovedTask(before, { taskId: '1', columnId: 'todo', after: '2' }, now);

    expect(after.tasks.find((task) => task.id === '1')?.updatedAt).toBe('2026-12-01T09:00:00Z');
  });

  it('completes a task moved into the done column and reopens one moved out of it', () => {
    const into = withMovedTask(
      board([boardTask('1', 'todo', 'a0')]),
      { taskId: '1', columnId: 'done' },
      now,
    );
    expect(into.tasks[0]?.completedAt).toBe(now.toISOString());

    const out = withMovedTask(into, { taskId: '1', columnId: 'todo' }, now);
    expect(out.tasks[0]?.completedAt).toBeNull();
  });
});
