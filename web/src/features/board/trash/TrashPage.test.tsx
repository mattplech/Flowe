// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';
import { server } from '../../../shared/testing/server';
import { renderWithRouter } from '../../../shared/testing/withRouter';
import { boardQuery, type Board, type Permission } from '../api';
import { trashQuery, type Deletion, type Trash, type TrashTask } from '../trashApi';
import { TrashPage } from './TrashPage';

const owner: Permission[] = [
  'view',
  'createTask',
  'updateTask',
  'deleteTask',
  'manageTags',
  'manageColumns',
  'viewActivityLog',
  'purgeTrash',
];

const ana = { id: 'user-ana', username: 'ana', displayName: 'Ana Lindqvist', avatar: null };

function deletion(at: string): Deletion {
  const purgeAt = new Date(new Date(at).getTime() + 30 * 86_400_000).toISOString();
  return { by: ana, at, purgeAt };
}

const now = new Date();
const daysAgo = (days: number) => new Date(now.getTime() - days * 86_400_000).toISOString();

function board(permissions: Permission[] = owner): Board {
  return {
    project: {
      id: 'project-web',
      key: 'WEB',
      name: 'Website relaunch',
      description: '',
      color: 'blue',
      taskCount: 1,
      memberCount: 1,
      lastChangedAt: daysAgo(0),
      version: 1,
      favorite: false,
    },
    columns: [
      {
        id: 'col-backlog',
        name: 'Backlog',
        color: 'slate',
        isDone: false,
        orderKey: 'a0',
        taskCount: 0,
        version: 1,
        revision: 1,
      },
      {
        id: 'col-done',
        name: 'Done',
        color: 'green',
        isDone: true,
        orderKey: 'a2',
        taskCount: 1,
        version: 1,
        revision: 1,
      },
    ],
    tasks: [],
    tags: [],
    members: [],
    permissions,
    sortModes: {},
  };
}

function task(key: string, columnId: string, overrides: Partial<TrashTask> = {}): TrashTask {
  return {
    id: `task-${key}`,
    key,
    columnId,
    title: `Task ${key}`,
    descriptionPreview: '',
    priority: 'normal',
    dueAt: null,
    updatedAt: daysAgo(3),
    completedAt: null,
    assignees: [],
    tags: [],
    deleted: deletion(daysAgo(1)),
    deletedWithColumn: false,
    ...overrides,
  };
}

function trash(): Trash {
  return {
    columns: [
      {
        id: 'col-backlog',
        name: 'Backlog',
        color: 'slate',
        isDone: false,
        deleted: null,
        tasks: [
          task('WEB-148', 'col-backlog', {
            tags: [{ id: 'tag-copy', name: 'Copy', color: 'amber', inTrash: true }],
          }),
        ],
      },
      {
        id: 'col-review',
        name: 'Design review',
        color: 'blue',
        isDone: false,
        deleted: deletion(daysAgo(2)),
        tasks: [
          task('WEB-139', 'col-review', { deleted: deletion(daysAgo(2)), deletedWithColumn: true }),
        ],
      },
    ],
    tags: [
      {
        id: 'tag-copy',
        name: 'Copy',
        color: 'amber',
        deleted: deletion(daysAgo(5)),
        taskCount: 12,
      },
    ],
  };
}

async function open(contents: Trash = trash(), permissions: Permission[] = owner) {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  queryClient.setQueryData(boardQuery('WEB').queryKey, board(permissions));
  queryClient.setQueryData(trashQuery('WEB').queryKey, contents);
  server.use(
    http.get('*/api/v1/projects/WEB/trash', () => HttpResponse.json(contents)),
    http.get('*/api/v1/projects/WEB/board', () => HttpResponse.json(board(permissions))),
  );
  await renderWithRouter(
    <QueryClientProvider client={queryClient}>
      <TrashPage projectKey="WEB" />
    </QueryClientProvider>,
  );
  return userEvent.setup();
}

describe('the trash view', () => {
  it('shows deleted columns, tasks and tags with who deleted them and the days left', async () => {
    await open();

    expect(screen.getByText('2 tasks · 1 column · 1 tag')).toBeDefined();
    const deletedColumn = screen.getByRole('region', { name: 'Design review, deleted' });
    expect(deletedColumn.textContent).toContain('Deleted');
    expect(deletedColumn.textContent).toContain('Ana Lindqvist');
    expect(deletedColumn.textContent).toContain('28 days left');
    // A task deleted with its column shows the column's deletion.
    const withColumn = within(deletedColumn).getByRole('article', {
      name: 'WEB-139: Task WEB-139',
    });
    expect(withColumn.textContent).toContain('With the column');
    // A column on the board holds its deleted tasks without being deleted itself.
    expect(screen.getByRole('region', { name: 'Backlog' })).toBeDefined();
    const tags = screen.getByRole('region', { name: /Deleted tags/ });
    expect(tags.textContent).toContain('Used by 12 tasks');
    expect(tags.textContent).toContain('Copy (in the trash)');
  });

  it('restores a task whose column is in the trash to a column the user picks', async () => {
    let restoredWith: unknown;
    server.use(
      http.post('*/api/v1/tasks/WEB-139/restore', async ({ request }) => {
        restoredWith = await request.json();
        return HttpResponse.json({});
      }),
    );
    const user = await open();

    await user.click(screen.getByRole('button', { name: 'Restore WEB-139' }));
    const dialog = screen.getByRole('dialog', { name: 'Restore WEB-139?' });
    expect(dialog.textContent).toContain('Its column, Design review, is in the trash too.');
    await user.click(within(dialog).getByRole('button', { name: 'Move to a column' }));
    await user.click(within(dialog).getByRole('button', { name: 'Restore to this column' }));

    await waitFor(() => {
      expect(restoredWith).toEqual({ columnId: 'col-backlog' });
    });
  });

  it('restores a task with its column when it was deleted together with it', async () => {
    let columnRestored = false;
    let taskRestored = false;
    server.use(
      http.post('*/api/v1/projects/WEB/columns/col-review/restore', () => {
        columnRestored = true;
        return HttpResponse.json({});
      }),
      http.post('*/api/v1/tasks/WEB-139/restore', () => {
        taskRestored = true;
        return HttpResponse.json({});
      }),
    );
    const user = await open();

    await user.click(screen.getByRole('button', { name: 'Restore WEB-139' }));
    await user.click(screen.getByRole('button', { name: 'Restore with column' }));

    await waitFor(() => {
      expect(columnRestored).toBe(true);
    });
    expect(taskRestored).toBe(false);
  });

  it('empties the trash after a confirmation that says what goes', async () => {
    let emptied = false;
    server.use(
      http.delete('*/api/v1/projects/WEB/trash', () => {
        emptied = true;
        return HttpResponse.json({ columns: 1, tasks: 1, tags: 1 });
      }),
    );
    const user = await open();

    await user.click(screen.getByRole('button', { name: 'Empty trash' }));
    const dialog = screen.getByRole('dialog', { name: 'Empty the trash?' });
    expect(dialog.textContent).toContain(
      '2 tasks, 1 column and 1 tag will be deleted permanently. This can’t be undone.',
    );
    expect(emptied).toBe(false);
    await user.click(within(dialog).getByRole('button', { name: 'Empty trash' }));

    await waitFor(() => {
      expect(emptied).toBe(true);
    });
  });

  it('says how many tasks go with a column deleted permanently', async () => {
    const user = await open();

    await user.click(
      screen.getByRole('button', { name: 'Delete the column Design review permanently' }),
    );

    expect(
      screen.getByRole('dialog', { name: 'Delete “Design review” permanently?' }).textContent,
    ).toContain('The column and its 1 task will be deleted permanently.');
  });

  it('shows an empty trash as such, with "Empty trash" disabled', async () => {
    await open({ columns: [], tags: [] });

    expect(screen.getByText('The trash is empty')).toBeDefined();
    expect(screen.getByRole('button', { name: 'Empty trash' }).hasAttribute('disabled')).toBe(true);
  });

  it('hides permanent deletion from users without PurgeTrash', async () => {
    await open(trash(), ['view', 'deleteTask', 'manageTags', 'manageColumns']);

    expect(screen.getByRole('button', { name: 'Restore WEB-148' })).toBeDefined();
    expect(screen.queryByRole('button', { name: 'Delete WEB-148 permanently' })).toBeNull();
    expect(screen.queryByRole('button', { name: 'Empty trash' })).toBeNull();
  });
});
