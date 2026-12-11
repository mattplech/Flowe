// SPDX-License-Identifier: AGPL-3.0-or-later

import { screen, waitFor } from '@testing-library/react';
import { http, HttpResponse } from 'msw';
import { describe, expect, it, vi } from 'vitest';
import { problem, server } from '../../shared/testing/server';
import type { NewTask, ProjectMember, TaskDetail } from './api';
import { CreateTaskDialog } from './CreateTaskDialog';
import { renderDialog } from './testing';

const members: ProjectMember[] = [
  {
    id: 'user-jana',
    username: 'jana',
    displayName: 'Jana Nováková',
    avatar: null,
    role: 'owner',
    canBeAssigned: true,
    joinedAt: '2026-11-01T09:00:00+01:00',
  },
  {
    id: 'user-tom',
    username: 'tom',
    displayName: 'Tom Reyes',
    avatar: null,
    role: 'member',
    canBeAssigned: true,
    joinedAt: '2026-11-02T09:00:00+01:00',
  },
  {
    id: 'user-sofia',
    username: 'sofia',
    displayName: 'Sofia Ortiz',
    avatar: null,
    role: 'viewer',
    canBeAssigned: false,
    joinedAt: '2026-11-03T09:00:00+01:00',
  },
];

const column = { id: 'column-todo', name: 'To Do', color: 'blue' as const, isDone: false };

const created: TaskDetail = {
  id: 'task-1',
  key: 'WEB-1',
  columnId: column.id,
  orderKey: 'a0',
  title: 'Write the FAQ',
  description: '',
  descriptionPreview: '',
  priority: 'critical',
  dueAt: null,
  createdAt: '2026-12-04T12:00:00+01:00',
  createdBy: { id: 'user-jana', username: 'jana', displayName: 'Jana Nováková' },
  updatedAt: '2026-12-04T12:00:00+01:00',
  completedAt: null,
  assignees: [],
  tags: [],
  version: 1,
  revision: 1,
};

async function open() {
  const handlers = { onClose: vi.fn(), onCreated: vi.fn(), onTagCreated: vi.fn() };
  const rendered = await renderDialog(() => (
    <CreateTaskDialog
      projectKey="WEB"
      column={column}
      members={members}
      projectTags={[{ id: 'tag-copy', name: 'Copy', color: 'violet', version: 1, revision: 1 }]}
      canManageTags
      {...handlers}
    />
  ));
  return { ...handlers, ...rendered };
}

describe('the create-task dialog', () => {
  it('creates the task in its column with the fields entered', async () => {
    let sent: NewTask | undefined;
    server.use(
      http.post('*/api/v1/projects/WEB/tasks', async ({ request }) => {
        sent = (await request.json()) as NewTask;
        return HttpResponse.json(created, { status: 201 });
      }),
    );
    const { user, onCreated } = await open();

    expect(screen.getByRole('dialog', { name: 'New task in To Do' })).toBeDefined();
    await user.type(screen.getByRole('textbox', { name: 'Title' }), 'Write the FAQ');
    await user.click(screen.getByRole('button', { name: /Priority/ }));
    await user.click(screen.getByRole('option', { name: 'Critical' }));
    await user.click(screen.getByRole('button', { name: 'Create' }));

    await waitFor(() => {
      expect(onCreated).toHaveBeenCalledWith(created);
    });
    expect(sent).toEqual({
      columnId: column.id,
      title: 'Write the FAQ',
      description: null,
      priority: 'critical',
      dueAt: null,
      assignees: [],
      tags: [],
    });
  });

  it('shows the server’s reasons at the fields', async () => {
    server.use(
      http.post('*/api/v1/projects/WEB/tasks', () =>
        problem(400, 'validation.failed', 'One or more fields are invalid.', {
          title: [{ code: 'required', message: 'Required.' }],
        }),
      ),
    );
    const { user } = await open();

    await user.click(screen.getByRole('button', { name: 'Create' }));

    expect(await screen.findByText('Required.')).toBeDefined();
  });

  it('closes at once when nothing was entered', async () => {
    const { user, onClose } = await open();

    await user.click(screen.getByRole('button', { name: 'Cancel' }));

    expect(onClose).toHaveBeenCalled();
  });

  it('asks before closing with anything entered', async () => {
    const { user, onClose } = await open();
    await user.type(screen.getByRole('textbox', { name: 'Title' }), 'Half a thought');

    await user.click(screen.getByRole('button', { name: 'Close' }));
    await user.click(await screen.findByRole('button', { name: 'Keep editing' }));
    expect(onClose).not.toHaveBeenCalled();

    await user.click(screen.getByRole('button', { name: 'Cancel' }));
    await user.click(await screen.findByRole('button', { name: 'Discard' }));
    expect(onClose).toHaveBeenCalled();
  });

  it('sends the tags chosen in the picker with the new task', async () => {
    let sent: NewTask | undefined;
    server.use(
      http.post('*/api/v1/projects/WEB/tasks', async ({ request }) => {
        sent = (await request.json()) as NewTask;
        return HttpResponse.json(created, { status: 201 });
      }),
    );
    const { user } = await open();

    await user.type(screen.getByRole('textbox', { name: 'Title' }), 'Write the FAQ');
    await user.click(screen.getByRole('button', { name: 'Add tag' }));
    await user.click(await screen.findByRole('option', { name: 'Copy' }));
    await user.keyboard('{Escape}');
    await user.click(screen.getByRole('button', { name: 'Create' }));

    await waitFor(() => {
      expect(sent?.tags).toEqual(['tag-copy']);
    });
  });
});
