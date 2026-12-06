// SPDX-License-Identifier: AGPL-3.0-or-later

import { screen, waitFor, within } from '@testing-library/react';
import { http, HttpResponse } from 'msw';
import { describe, expect, it, vi } from 'vitest';
import { problem, server } from '../../shared/testing/server';
import type { TaskChanges, TaskDetail } from './api';
import { TaskDetailDialog, type TaskDetailDialogProps } from './TaskDetailDialog';
import { renderDialog } from './testing';

const now = new Date('2026-12-04T12:00:00Z');

const task: TaskDetail = {
  id: '0193a8a0-0000-7000-8000-0000000000t1',
  key: 'WEB-42',
  columnId: 'column-todo',
  orderKey: 'a0',
  title: 'Pricing page copy',
  description: '## Scope\n\n- Comparison table',
  descriptionPreview: 'Scope Comparison table',
  priority: 'high',
  dueAt: '2026-12-10T23:59:00+01:00',
  createdAt: '2026-11-24T10:12:00+01:00',
  createdBy: { id: 'user-jana', username: 'jana', displayName: 'Jana Nováková' },
  updatedAt: '2026-12-04T06:00:00+01:00',
  completedAt: null,
  version: 3,
  revision: 5,
};

const columns = [
  { id: 'column-todo', name: 'To Do', color: 'blue' as const, isDone: false },
  { id: 'column-done', name: 'Done', color: 'green' as const, isDone: true },
];

function serve(found: TaskDetail = task) {
  server.use(http.get('*/api/v1/tasks/WEB-42', () => HttpResponse.json(found)));
}

async function open(props: Partial<TaskDetailDialogProps> = {}) {
  const handlers = { onChanged: vi.fn(), onDeleted: vi.fn() };
  const rendered = await renderDialog((leave) => (
    <TaskDetailDialog
      taskKey="WEB-42"
      columns={columns}
      canEdit
      canDelete
      now={now}
      onClose={leave}
      {...handlers}
      {...props}
    />
  ));
  await screen.findByRole('heading', { name: 'Pricing page copy' });
  return { ...handlers, ...rendered };
}

describe('the task detail dialog', () => {
  it('shows the task formatted and read-only', async () => {
    serve();
    await open();

    const dialog = screen.getByRole('dialog', { name: 'Task WEB-42: Pricing page copy' });
    expect(within(dialog).getByRole('heading', { name: 'Scope' })).toBeDefined();
    expect(within(dialog).getAllByRole('img', { name: 'High priority' })).toHaveLength(2);
    expect(dialog.textContent).toContain('Due: Dec 10, 23:59');
    expect(within(dialog).getByTitle('Due in 6 days')).toBeDefined();
    expect(dialog.textContent).toContain('Nov 24, 10:12 by Jana Nováková');
    expect(dialog.textContent).toContain('To Do');
    expect(within(dialog).queryByRole('textbox')).toBeNull();
  });

  it('offers Edit and Delete in the options menu, as permissions allow', async () => {
    serve();
    const { user } = await open({ canEdit: false });

    await user.click(screen.getByRole('button', { name: 'Task options' }));

    expect(screen.getAllByRole('menuitem').map((item) => item.textContent)).toEqual([
      'Delete task',
    ]);
  });

  it('hides the options menu when it would be empty', async () => {
    serve();
    await open({ canEdit: false, canDelete: false });

    expect(screen.queryByRole('button', { name: 'Task options' })).toBeNull();
  });

  it('saves the changed fields with the version they were edited on', async () => {
    serve();
    let sent: TaskChanges | undefined;
    server.use(
      http.patch('*/api/v1/tasks/WEB-42', async ({ request }) => {
        sent = (await request.json()) as TaskChanges;
        return HttpResponse.json({ ...task, title: 'Pricing copy', version: 4 });
      }),
    );
    const { user, onChanged } = await open();

    await user.click(screen.getByRole('button', { name: 'Task options' }));
    await user.click(screen.getByRole('menuitem', { name: 'Edit' }));
    const title = screen.getByRole('textbox', { name: 'Title' });
    await user.clear(title);
    await user.type(title, 'Pricing copy');
    expect(screen.getByText('Unsaved changes')).toBeDefined();
    await user.click(screen.getByRole('button', { name: 'Save' }));

    await waitFor(() => {
      expect(onChanged).toHaveBeenCalled();
    });
    expect(sent).toEqual({ title: 'Pricing copy', version: 3 });
    expect(await screen.findByRole('heading', { name: 'Pricing copy' })).toBeDefined();
  });

  it('keeps the form and offers Reload when someone else changed the task', async () => {
    serve();
    server.use(
      http.patch('*/api/v1/tasks/WEB-42', () =>
        problem(409, 'concurrency.conflict', 'Someone else changed this in the meantime.'),
      ),
    );
    const { user } = await open();

    await user.click(screen.getByRole('button', { name: 'Task options' }));
    await user.click(screen.getByRole('menuitem', { name: 'Edit' }));
    await user.type(screen.getByRole('textbox', { name: 'Title' }), '!');
    await user.click(screen.getByRole('button', { name: 'Save' }));

    expect(await screen.findByText(/Someone else changed this task in the meantime/)).toBeDefined();
    expect(screen.getByRole('textbox', { name: 'Title' })).toHaveProperty(
      'value',
      'Pricing page copy!',
    );
    expect(screen.getByRole('button', { name: 'Reload' })).toBeDefined();
  });

  it('asks before closing with unsaved changes: Keep editing returns, Discard closes', async () => {
    serve();
    const { user } = await open();
    await user.click(screen.getByRole('button', { name: 'Task options' }));
    await user.click(screen.getByRole('menuitem', { name: 'Edit' }));
    await user.type(screen.getByRole('textbox', { name: 'Title' }), ' v2');

    await user.click(screen.getByRole('button', { name: 'Close' }));
    await user.click(await screen.findByRole('button', { name: 'Keep editing' }));

    expect(screen.getByRole('textbox', { name: 'Title' })).toHaveProperty(
      'value',
      'Pricing page copy v2',
    );

    await user.click(screen.getByRole('button', { name: 'Close' }));
    await user.click(await screen.findByRole('button', { name: 'Discard' }));

    expect(await screen.findByText('Elsewhere')).toBeDefined();
  });

  it('closes without asking when nothing was changed', async () => {
    serve();
    const { user } = await open();

    await user.click(screen.getByRole('button', { name: 'Close' }));

    expect(await screen.findByText('Elsewhere')).toBeDefined();
  });

  it('deletes the task only once confirmed', async () => {
    serve();
    let deleted = false;
    server.use(
      http.delete('*/api/v1/tasks/WEB-42', () => {
        deleted = true;
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { user, onDeleted } = await open();

    await user.click(screen.getByRole('button', { name: 'Task options' }));
    await user.click(screen.getByRole('menuitem', { name: 'Delete task' }));
    expect(deleted).toBe(false);
    await user.click(
      within(screen.getByRole('dialog', { name: 'Delete task?' })).getByRole('button', {
        name: 'Delete task',
      }),
    );

    await waitFor(() => {
      expect(onDeleted).toHaveBeenCalledWith(task);
    });
    expect(deleted).toBe(true);
  });

  it('says so when the task doesn’t exist', async () => {
    server.use(
      http.get('*/api/v1/tasks/WEB-42', () => problem(404, 'task.not_found', 'No such task.')),
    );
    await renderDialog((leave) => (
      <TaskDetailDialog
        taskKey="WEB-42"
        columns={columns}
        canEdit
        canDelete
        now={now}
        onClose={leave}
        onChanged={vi.fn()}
        onDeleted={vi.fn()}
      />
    ));

    expect(
      await screen.findByText('This task doesn’t exist, or it has been deleted.'),
    ).toBeDefined();
  });
});
