// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { Suspense } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { flushPendingRemovals, usePendingRemovalsStore } from '../../shared/lib';
import { handlers, problem, server } from '../../shared/testing/server';
import { ReauthenticationProvider } from '../auth';
import type { PermissionCode, ProjectDetails } from './api';
import type { Member } from './membersApi';
import { ProjectDetailsDialog } from './ProjectDetailsDialog';
import { ProjectSettingsDialog } from './ProjectSettingsDialog';

const project = { key: 'WEB', name: 'Website relaunch', color: 'blue' as const };
const jana = { id: 'jana', username: 'jana', displayName: 'Jana Petrova' };

function details(permissions: PermissionCode[] = ['view', 'manageProject']): ProjectDetails {
  return {
    id: 'project-web',
    key: 'WEB',
    name: 'Website relaunch',
    description: 'Rebuild **flowe.dev** before the 2.0 release.',
    color: 'blue',
    tags: [],
    owner: jana,
    memberCount: 2,
    taskCount: 31,
    createdAt: '2026-11-02T09:00:00+01:00',
    createdBy: jana,
    lastChangedAt: '2026-12-10T09:00:00+01:00',
    version: 3,
    permissions,
  };
}

const members: Member[] = [
  {
    ...jana,
    avatar: null,
    role: 'owner',
    canBeAssigned: true,
    joinedAt: '2026-11-02T09:00:00+01:00',
  },
  {
    id: 'mira',
    username: 'mira',
    displayName: 'Mira Kowalski',
    avatar: null,
    role: 'admin',
    canBeAssigned: true,
    joinedAt: '2026-11-03T09:00:00+01:00',
  },
];

function serve(current: ProjectDetails = details()) {
  server.use(
    handlers.signedIn('Jana Petrova'),
    http.get('*/api/v1/projects/WEB', () => HttpResponse.json(current)),
    http.get('*/api/v1/projects/WEB/members', () => HttpResponse.json(members)),
  );
}

function renderWithProviders(dialog: React.ReactNode) {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={queryClient}>
      <Suspense>
        <ReauthenticationProvider>{dialog}</ReauthenticationProvider>
      </Suspense>
    </QueryClientProvider>,
  );
  return userEvent.setup();
}

function openSettings() {
  const callbacks = {
    onSaved: vi.fn(),
    onOwnershipTransferred: vi.fn(),
    onDeleted: vi.fn(),
    onTaskTagsChanged: vi.fn(),
  };
  const user = renderWithProviders(
    <ProjectSettingsDialog
      project={project}
      currentUserId="jana"
      onClose={vi.fn()}
      {...callbacks}
    />,
  );
  return { user, ...callbacks };
}

describe('the project settings', () => {
  it('save only what changed, with the version they were opened on, and show the key locked', async () => {
    serve();
    let sent: unknown;
    server.use(
      http.patch('*/api/v1/projects/WEB', async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({ ...details(), name: 'Website 2.0', version: 4 });
      }),
    );
    const { user, onSaved } = openSettings();

    const name = await screen.findByRole('textbox', { name: 'Name' });
    expect(screen.getByRole('textbox', { name: 'Project key' })).toHaveProperty('readOnly', true);
    expect(screen.getByRole('button', { name: 'Save changes' })).toHaveProperty('disabled', true);

    await user.clear(name);
    await user.type(name, 'Website 2.0');
    expect(screen.getByText('Unsaved changes')).toBeDefined();
    await user.click(screen.getByRole('button', { name: 'Save changes' }));

    await waitFor(() => {
      expect(onSaved).toHaveBeenCalled();
    });
    expect(sent).toEqual({ version: 3, name: 'Website 2.0' });
  });

  it('say when someone else changed the settings, and Reload brings their change', async () => {
    serve();
    server.use(
      http.patch('*/api/v1/projects/WEB', () =>
        problem(409, 'concurrency.conflict', 'Someone else changed this in the meantime.'),
      ),
    );
    const { user } = openSettings();

    const name = await screen.findByRole('textbox', { name: 'Name' });
    await user.type(name, '!');
    await user.click(screen.getByRole('button', { name: 'Save changes' }));

    expect(await screen.findByText(/Someone else changed these settings/)).toBeDefined();
    server.use(
      http.get('*/api/v1/projects/WEB', () =>
        HttpResponse.json({ ...details(), name: 'Renamed elsewhere', version: 4 }),
      ),
    );
    await user.click(screen.getByRole('button', { name: 'Reload' }));

    await waitFor(() => {
      expect(screen.getByRole('textbox', { name: 'Name' })).toHaveProperty(
        'value',
        'Renamed elsewhere',
      );
    });
  });

  it('transfer the ownership to the member chosen', async () => {
    serve();
    let sent: unknown;
    server.use(
      http.post('*/api/v1/projects/WEB/ownership', async ({ request }) => {
        sent = await request.json();
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { user, onOwnershipTransferred } = openSettings();

    await user.click(await screen.findByRole('tab', { name: 'Danger zone' }));
    await user.click(screen.getByRole('button', { name: 'Transfer ownership' }));
    const dialog = await screen.findByRole('dialog', { name: 'Transfer ownership?' });
    // The user themselves isn't offered: only the other members are.
    expect(within(dialog).getByRole('button', { name: /Mira Kowalski · Admin/ })).toBeDefined();
    await user.click(within(dialog).getByRole('button', { name: 'Transfer ownership' }));

    await waitFor(() => {
      expect(onOwnershipTransferred).toHaveBeenCalled();
    });
    expect(sent).toEqual({ userId: 'mira' });
  });

  it('delete the project only once its name is typed', async () => {
    serve();
    const deleted = vi.fn();
    server.use(
      http.delete('*/api/v1/projects/WEB', () => {
        deleted();
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { user, onDeleted } = openSettings();

    await user.click(await screen.findByRole('tab', { name: 'Danger zone' }));
    await user.click(screen.getByRole('button', { name: 'Delete project' }));
    const dialog = await screen.findByRole('dialog', { name: 'Delete Website relaunch?' });
    const confirm = within(dialog).getByRole('button', { name: 'Delete project' });
    expect(confirm).toHaveProperty('disabled', true);

    await user.type(
      within(dialog).getByRole('textbox', { name: 'Type Website relaunch to confirm' }),
      'Website',
    );
    expect(confirm).toHaveProperty('disabled', true);
    await user.type(
      within(dialog).getByRole('textbox', { name: 'Type Website relaunch to confirm' }),
      ' relaunch',
    );
    await user.click(confirm);

    await waitFor(() => {
      expect(onDeleted).toHaveBeenCalled();
    });
    expect(deleted).toHaveBeenCalledOnce();
  });

  it('ask for the password when the server wants it, then delete', async () => {
    serve();
    let confirmed = false;
    server.use(
      http.post('*/api/v1/session/reauthenticate', () => {
        confirmed = true;
        return new HttpResponse(null, { status: 204 });
      }),
      http.delete('*/api/v1/projects/WEB', () =>
        confirmed
          ? new HttpResponse(null, { status: 204 })
          : problem(403, 'auth.reauthentication_required', 'Confirm it’s you first.'),
      ),
    );
    const { user, onDeleted } = openSettings();

    await user.click(await screen.findByRole('tab', { name: 'Danger zone' }));
    await user.click(screen.getByRole('button', { name: 'Delete project' }));
    const dialog = await screen.findByRole('dialog', { name: 'Delete Website relaunch?' });
    await user.type(within(dialog).getByRole('textbox'), 'Website relaunch');
    await user.click(within(dialog).getByRole('button', { name: 'Delete project' }));

    const confirm = await screen.findByRole('dialog', { name: 'Confirm it’s you' });
    await user.type(within(confirm).getByLabelText('Password'), 'violet pinecone harbor');
    await user.click(within(confirm).getByRole('button', { name: 'Confirm' }));

    await waitFor(() => {
      expect(onDeleted).toHaveBeenCalled();
    });
  });
});

describe('Project details', () => {
  it('show the description, the Owner, the members and the counts, read-only', async () => {
    serve(details(['view']));
    const onOpenMembers = vi.fn();
    const user = renderWithProviders(
      <ProjectDetailsDialog
        project={project}
        onClose={vi.fn()}
        onOpenSettings={vi.fn()}
        onOpenMembers={onOpenMembers}
      />,
    );

    expect(await screen.findByText('flowe.dev')).toBeDefined();
    expect(screen.getByText('31')).toBeDefined();
    expect(screen.getByText(/Nov 2, 2026 by/)).toBeDefined();
    expect(screen.queryByRole('textbox')).toBeNull();
    // A Viewer can't open the settings, so the button isn't there.
    expect(screen.queryByRole('button', { name: 'Project settings' })).toBeNull();

    await user.click(screen.getByRole('button', { name: /2 members/ }));
    expect(onOpenMembers).toHaveBeenCalled();
  });

  it('offer the settings to those who may open them', async () => {
    serve();
    const onOpenSettings = vi.fn();
    const user = renderWithProviders(
      <ProjectDetailsDialog project={project} onClose={vi.fn()} onOpenSettings={onOpenSettings} />,
    );

    await user.click(await screen.findByRole('button', { name: 'Project settings' }));
    expect(onOpenSettings).toHaveBeenCalled();
  });

  it('shows a user with ManageTags but not ManageProject only the task tags', async () => {
    serve(details(['view', 'manageTags']));
    server.use(http.get('*/api/v1/projects/WEB/tags', () => HttpResponse.json([])));
    openSettings();

    const sections = await screen.findByRole('tablist', { name: 'Sections' });
    expect(
      within(sections)
        .getAllByRole('tab')
        .map((tab) => tab.textContent),
    ).toEqual(['Task tags']);
    expect(await screen.findByRole('button', { name: 'New task tag' })).toBeDefined();
  });

  it('creates a task tag, and asks before deleting one for good', async () => {
    serve(details(['view', 'manageProject', 'manageTags']));
    let tags = [{ id: 'tag-copy', name: 'Copy', color: 'violet', version: 1, revision: 1 }];
    let createdWith: unknown;
    let deleted = false;
    server.use(
      http.get('*/api/v1/projects/WEB/tags', () => HttpResponse.json(tags)),
      http.post('*/api/v1/projects/WEB/tags', async ({ request }) => {
        createdWith = await request.json();
        const created = {
          id: 'tag-research',
          name: 'Research',
          color: 'blue',
          version: 1,
          revision: 1,
        };
        tags = [...tags, created];
        return HttpResponse.json(created, { status: 201 });
      }),
      http.delete('*/api/v1/projects/WEB/tags/tag-copy', () => {
        deleted = true;
        tags = tags.filter((tag) => tag.id !== 'tag-copy');
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { user, onTaskTagsChanged } = openSettings();

    await user.click(await screen.findByRole('tab', { name: 'Task tags' }));
    await user.click(await screen.findByRole('button', { name: 'New task tag' }));
    await user.type(screen.getByRole('textbox', { name: 'Name' }), 'Research');
    await user.click(screen.getByRole('button', { name: 'Add' }));
    await waitFor(() => {
      expect(screen.getByRole('list', { name: 'Task tags' }).textContent).toContain('Research');
    });
    expect(createdWith).toEqual({ name: 'Research', color: 'blue' });
    expect(onTaskTagsChanged).toHaveBeenCalled();

    await user.click(screen.getByRole('button', { name: 'Delete Copy' }));
    const confirm = await screen.findByRole('dialog', { name: 'Delete the tag “Copy”?' });
    expect(deleted).toBe(false);
    await user.click(within(confirm).getByRole('button', { name: 'Delete tag' }));

    await waitFor(() => {
      expect(deleted).toBe(true);
    });
  });

  it('deletes a project tag only when its Undo popup has run out, hiding it meanwhile', async () => {
    const current = {
      ...details(),
      tags: [{ id: 'ptag-design', name: 'Design', color: 'rose' as const, version: 1 }],
    };
    serve(current);
    let deleted = false;
    server.use(
      http.delete('*/api/v1/projects/WEB/project-tags/ptag-design', () => {
        deleted = true;
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { user } = openSettings();

    await user.click(await screen.findByRole('tab', { name: 'Project tags' }));
    await user.click(await screen.findByRole('button', { name: 'Delete Design' }));

    expect(screen.queryByRole('list', { name: 'Project tags' })).toBeNull();
    expect(usePendingRemovalsStore.getState().removals.map((removal) => removal.message)).toEqual([
      'Deleted the project tag “Design”',
    ]);
    expect(deleted).toBe(false);
    await flushPendingRemovals();
    expect(deleted).toBe(true);
  });
});
