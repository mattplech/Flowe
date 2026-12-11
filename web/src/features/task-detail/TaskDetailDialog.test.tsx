// SPDX-License-Identifier: AGPL-3.0-or-later

import { screen, waitFor, within } from '@testing-library/react';
import { http, HttpResponse } from 'msw';
import { describe, expect, it, vi } from 'vitest';
import { flushPendingRemovals, usePendingRemovalsStore } from '../../shared/lib';
import { conflict, problem, server } from '../../shared/testing/server';
import type { ProjectMember, TaskChanges, TaskDetail, TaskTag } from './api';
import { TaskDetailDialog, type TaskDetailDialogProps } from './TaskDetailDialog';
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
  assignees: [],
  tags: [],
  version: 3,
  revision: 5,
};

const content: TaskTag = {
  id: 'tag-content',
  name: 'Content',
  color: 'green',
  version: 1,
  revision: 1,
};
const copy: TaskTag = { id: 'tag-copy', name: 'Copy', color: 'violet', version: 1, revision: 1 };
const projectTags: TaskTag[] = [
  content,
  { id: 'tag-marketing', name: 'Marketing', color: 'amber', version: 1, revision: 1 },
  copy,
];

const columns = [
  { id: 'column-todo', name: 'To Do', color: 'blue' as const, isDone: false },
  { id: 'column-done', name: 'Done', color: 'green' as const, isDone: true },
];

function serve(found: TaskDetail = task) {
  server.use(http.get('*/api/v1/tasks/WEB-42', () => HttpResponse.json(found)));
}

async function open(props: Partial<TaskDetailDialogProps> = {}) {
  const handlers = { onChanged: vi.fn(), onDeleted: vi.fn(), onTagCreated: vi.fn() };
  const rendered = await renderDialog((leave) => (
    <TaskDetailDialog
      taskKey="WEB-42"
      projectKey="WEB"
      columns={columns}
      members={members}
      projectTags={projectTags}
      canEdit
      canManageTags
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

  it('keeps the form, shows the other change and offers Reload', async () => {
    const theirs: TaskDetail = { ...task, priority: 'critical', dueAt: null, version: 4 };
    serve();
    server.use(http.patch('*/api/v1/tasks/WEB-42', () => conflict(theirs)));
    const { user } = await open();

    await user.click(screen.getByRole('button', { name: 'Task options' }));
    await user.click(screen.getByRole('menuitem', { name: 'Edit' }));
    await user.type(screen.getByRole('textbox', { name: 'Title' }), '!');
    await user.click(screen.getByRole('button', { name: 'Save' }));

    const notice = await screen.findByRole('alert');
    expect(notice.textContent).toContain('Someone else changed this task in the meantime.');
    expect(notice.textContent).toContain('PriorityCritical');
    expect(notice.textContent).toContain('Due dateNone');
    expect(notice.textContent).not.toContain('Title');
    expect(screen.getByRole('textbox', { name: 'Title' })).toHaveProperty(
      'value',
      'Pricing page copy!',
    );

    // Reload drops the user's edit and shows the task as it is now.
    serve(theirs);
    await user.click(within(notice).getByRole('button', { name: 'Reload' }));

    expect(await screen.findByText('Critical')).toBeDefined();
    expect(screen.queryByRole('textbox', { name: 'Title' })).toBeNull();
  });

  it('overwrites with only the fields the user changed, sent with the version they have now', async () => {
    const theirs: TaskDetail = { ...task, priority: 'critical', version: 4 };
    const sent: TaskChanges[] = [];
    serve();
    server.use(
      http.patch('*/api/v1/tasks/WEB-42', async ({ request }) => {
        const changes = (await request.json()) as TaskChanges;
        sent.push(changes);
        return changes.version === theirs.version
          ? HttpResponse.json({ ...theirs, title: changes.title ?? theirs.title, version: 5 })
          : conflict(theirs);
      }),
    );
    const { user, onChanged } = await open();

    await user.click(screen.getByRole('button', { name: 'Task options' }));
    await user.click(screen.getByRole('menuitem', { name: 'Edit' }));
    await user.type(screen.getByRole('textbox', { name: 'Title' }), '!');
    await user.click(screen.getByRole('button', { name: 'Save' }));
    await user.click(await screen.findByRole('button', { name: 'Overwrite' }));

    await waitFor(() => {
      expect(onChanged).toHaveBeenCalled();
    });
    expect(sent).toEqual([
      { version: 3, title: 'Pricing page copy!' },
      { version: 4, title: 'Pricing page copy!' },
    ]);
    expect(onChanged.mock.calls[0]?.[0]).toMatchObject({
      title: 'Pricing page copy!',
      priority: 'critical',
    });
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
        projectKey="WEB"
        columns={columns}
        members={members}
        projectTags={projectTags}
        canEdit
        canManageTags
        canDelete
        now={now}
        onClose={leave}
        onChanged={vi.fn()}
        onDeleted={vi.fn()}
        onTagCreated={vi.fn()}
      />
    ));

    expect(
      await screen.findByText('This task doesn’t exist, or it has been deleted.'),
    ).toBeDefined();
  });

  it('unassigns someone only when the Undo popup has run out, hiding them meanwhile', async () => {
    const tom = { id: 'user-tom', username: 'tom', displayName: 'Tom Reyes', avatar: null };
    serve({ ...task, assignees: [tom] });
    let removed = false;
    server.use(
      http.delete('*/api/v1/tasks/WEB-42/assignees/user-tom', () => {
        removed = true;
        return HttpResponse.json({ ...task, assignees: [], revision: 6 });
      }),
    );
    const { user, onChanged } = await open();

    await user.click(screen.getByRole('button', { name: 'Unassign Tom Reyes' }));

    expect(screen.queryByText('Tom Reyes')).toBeNull();
    expect(usePendingRemovalsStore.getState().removals.map((removal) => removal.message)).toEqual([
      'Tom Reyes unassigned from WEB-42',
    ]);
    expect(removed).toBe(false);

    await flushPendingRemovals();

    expect(removed).toBe(true);
    expect(onChanged).toHaveBeenCalledWith(expect.objectContaining({ assignees: [] }));
  });

  it('assigns members whose role can be assigned, from the picker', async () => {
    serve();
    let assigned: string | undefined;
    server.use(
      http.put('*/api/v1/tasks/WEB-42/assignees/:userId', ({ params }) => {
        assigned = String(params.userId);
        return HttpResponse.json({
          ...task,
          assignees: [{ id: 'user-tom', username: 'tom', displayName: 'Tom Reyes', avatar: null }],
        });
      }),
    );
    const { user, onChanged } = await open();

    await user.click(screen.getByRole('button', { name: 'Assign' }));
    const picker = await screen.findByRole('listbox', { name: 'Members' });
    expect(within(picker).queryByRole('option', { name: /Sofia Ortiz/ })).toBeNull();
    await user.click(within(picker).getByRole('option', { name: /Tom Reyes/ }));

    await waitFor(() => {
      expect(onChanged).toHaveBeenCalled();
    });
    expect(assigned).toBe('user-tom');
  });

  it('takes back an unassignment when the same person is chosen again while Undo shows', async () => {
    const tom = { id: 'user-tom', username: 'tom', displayName: 'Tom Reyes', avatar: null };
    serve({ ...task, assignees: [tom] });
    let requests = 0;
    server.use(
      http.all('*/api/v1/tasks/WEB-42/assignees/user-tom', () => {
        requests += 1;
        return HttpResponse.json({ ...task, assignees: [tom] });
      }),
    );
    const { user } = await open();

    await user.click(screen.getByRole('button', { name: 'Unassign Tom Reyes' }));
    await user.click(screen.getByRole('button', { name: 'Assign' }));
    const picker = await screen.findByRole('listbox', { name: 'Members' });
    await user.click(within(picker).getByRole('option', { name: /Tom Reyes/ }));
    expect(
      within(picker)
        .getByRole('option', { name: /Tom Reyes/ })
        .getAttribute('aria-selected'),
    ).toBe('true');
    await user.keyboard('{Escape}');

    expect(await screen.findByRole('button', { name: 'Unassign Tom Reyes' })).toBeDefined();
    expect(usePendingRemovalsStore.getState().removals).toEqual([]);
    await flushPendingRemovals();
    expect(requests).toBe(0);
  });

  it('closes the picker with Escape without unassigning anyone', async () => {
    const tom = { id: 'user-tom', username: 'tom', displayName: 'Tom Reyes', avatar: null };
    serve({ ...task, assignees: [tom] });
    const { user } = await open();

    await user.click(screen.getByRole('button', { name: 'Assign' }));
    const picker = await screen.findByRole('listbox', { name: 'Members' });
    await user.click(within(picker).getByRole('option', { name: /Jana Nováková/ }));
    await user.keyboard('{Escape}');

    expect(usePendingRemovalsStore.getState().removals).toEqual([]);
  });

  it('shows the assignees without the controls to a Viewer', async () => {
    serve({
      ...task,
      assignees: [{ id: 'user-tom', username: 'tom', displayName: 'Tom Reyes', avatar: null }],
    });
    await open({ canEdit: false, canDelete: false });

    expect(screen.getByText('Tom Reyes')).toBeDefined();
    expect(screen.queryByRole('button', { name: 'Unassign Tom Reyes' })).toBeNull();
    expect(screen.queryByRole('button', { name: 'Assign' })).toBeNull();
  });

  it('shows the task’s tags and adds one from the picker, which lists the project’s tags by name', async () => {
    serve({ ...task, tags: [content] });
    let added: string | undefined;
    server.use(
      http.put('*/api/v1/tasks/WEB-42/tags/:tagId', ({ params }) => {
        added = String(params.tagId);
        return HttpResponse.json({ ...task, tags: [content, copy] });
      }),
    );
    const { user, onChanged } = await open();

    expect(screen.getByRole('list', { name: 'Tags' }).textContent).toContain('Content');
    await user.click(screen.getByRole('button', { name: 'Add tag' }));
    const picker = await screen.findByRole('listbox', { name: 'Tags of the project' });
    expect(
      within(picker)
        .getAllByRole('option')
        .map((option) => option.textContent),
    ).toEqual(['Content', 'Copy', 'Marketing']);
    expect(screen.getByText('1 of 20 tags on this task')).toBeDefined();
    await user.click(within(picker).getByRole('option', { name: 'Copy' }));

    await waitFor(() => {
      expect(onChanged).toHaveBeenCalled();
    });
    expect(added).toBe('tag-copy');
  });

  it('removes a tag only when the Undo popup has run out, hiding it meanwhile', async () => {
    serve({ ...task, tags: [content] });
    let removed = false;
    server.use(
      http.delete('*/api/v1/tasks/WEB-42/tags/tag-content', () => {
        removed = true;
        return HttpResponse.json({ ...task, tags: [], revision: 6 });
      }),
    );
    const { user, onChanged } = await open();

    await user.click(screen.getByRole('button', { name: 'Remove the tag Content' }));

    expect(screen.queryByRole('list', { name: 'Tags' })).toBeNull();
    expect(usePendingRemovalsStore.getState().removals.map((removal) => removal.message)).toEqual([
      '“Content” removed from WEB-42',
    ]);
    expect(removed).toBe(false);

    await flushPendingRemovals();

    expect(removed).toBe(true);
    expect(onChanged).toHaveBeenCalledWith(expect.objectContaining({ tags: [] }));
  });

  it('creates a tag that the search names, in the chosen color, and adds it to the task', async () => {
    serve();
    const research: TaskTag = {
      id: 'tag-research',
      name: 'Research',
      color: 'rose',
      version: 1,
      revision: 1,
    };
    let createdWith: unknown;
    server.use(
      http.post('*/api/v1/projects/WEB/tags', async ({ request }) => {
        createdWith = await request.json();
        return HttpResponse.json(research, { status: 201 });
      }),
      http.put('*/api/v1/tasks/WEB-42/tags/tag-research', () =>
        HttpResponse.json({ ...task, tags: [research] }),
      ),
    );
    const { user, onChanged, onTagCreated } = await open();

    await user.click(screen.getByRole('button', { name: 'Add tag' }));
    await user.type(await screen.findByRole('searchbox', { name: 'Search tags' }), 'Research');
    expect(screen.getByText('No tag named “Research”')).toBeDefined();
    await user.click(screen.getByRole('button', { name: 'Create “Research” in Rose' }));

    await waitFor(() => {
      expect(onChanged).toHaveBeenCalledWith(expect.objectContaining({ tags: [research] }));
    });
    expect(createdWith).toEqual({ name: 'Research', color: 'rose' });
    expect(onTagCreated).toHaveBeenCalledWith(research);
  });

  it('offers no "Create tag" without ManageTags', async () => {
    serve({ ...task, tags: [content] });
    const { user } = await open({ canManageTags: false });

    await user.click(screen.getByRole('button', { name: 'Add tag' }));
    await user.type(await screen.findByRole('searchbox', { name: 'Search tags' }), 'Research');
    expect(screen.queryByRole('group', { name: /Create tag/ })).toBeNull();
  });
});
