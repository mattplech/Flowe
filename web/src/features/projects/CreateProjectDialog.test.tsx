// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { describe, expect, it, vi } from 'vitest';
import { problem, server } from '../../shared/testing/server';
import type { ApiProjectSummary, CreateProjectRequest } from './api';
import { CreateProjectDialog } from './CreateProjectDialog';

const takenKeys = new Set(['WEB']);

const created: ApiProjectSummary = {
  id: '0193a8a0-0000-7000-8000-0000000000aa',
  key: 'MW',
  name: 'Marketing Website',
  color: 'teal',
  tags: [],
  owner: { id: 'user-jana', username: 'jana', displayName: 'Jana Nováková' },
  taskCount: 0,
  lastChangedAt: '2026-12-03T10:00:00+01:00',
  permissions: ['view', 'manageProject'],
  favorite: false,
};

/** The key check as the server answers it: initials of the name, or whether a key is taken. */
const keyCheck = http.get('*/api/v1/project-keys/availability', ({ request }) => {
  const query = new URL(request.url).searchParams;
  const key = query.get('key');
  if (key !== null) {
    return HttpResponse.json({ key, available: !takenKeys.has(key) });
  }
  const initials = (query.get('name') ?? '')
    .split(' ')
    .map((word) => word.charAt(0).toUpperCase())
    .join('');
  return HttpResponse.json({ key: initials, available: true });
});

function renderDialog() {
  const onCreated = vi.fn();
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={queryClient}>
      <CreateProjectDialog isOpen onClose={vi.fn()} onCreated={onCreated} />
    </QueryClientProvider>,
  );
  return { onCreated, user: userEvent.setup() };
}

describe('the new project dialog', () => {
  it('generates the key from the name and creates the project with it', async () => {
    let sent: CreateProjectRequest | undefined;
    server.use(
      keyCheck,
      http.post('*/api/v1/projects', async ({ request }) => {
        sent = (await request.json()) as CreateProjectRequest;
        return HttpResponse.json(created, { status: 201 });
      }),
    );
    const { onCreated, user } = renderDialog();

    await user.type(screen.getByRole('textbox', { name: 'Name' }), 'Marketing Website');

    await waitFor(() => {
      expect(screen.getByRole('textbox', { name: 'Project key' })).toHaveProperty('value', 'MW');
    });
    expect(await screen.findByText('Available')).toBeDefined();
    expect(screen.getByText(/Tasks will be numbered MW-1, MW-2/)).toBeDefined();

    await user.click(screen.getByRole('radio', { name: 'Teal' }));
    await user.click(screen.getByRole('button', { name: 'Create project' }));

    await waitFor(() => {
      expect(onCreated).toHaveBeenCalledWith(created);
    });
    // A generated key isn't sent, so the server takes the next free one if it was taken meanwhile.
    expect(sent).toEqual({
      name: 'Marketing Website',
      key: null,
      description: null,
      color: 'teal',
      tags: [],
    });
  });

  it('creates the project with the project tags added in the dialog, refusing a name twice', async () => {
    let sent: CreateProjectRequest | undefined;
    server.use(
      keyCheck,
      http.post('*/api/v1/projects', async ({ request }) => {
        sent = (await request.json()) as CreateProjectRequest;
        return HttpResponse.json(created, { status: 201 });
      }),
    );
    const { onCreated, user } = renderDialog();
    await user.type(screen.getByRole('textbox', { name: 'Name' }), 'Marketing Website');

    await user.click(screen.getByRole('button', { name: 'New project tag' }));
    let editor = screen.getByRole('group', { name: 'New tag' });
    await user.type(within(editor).getByRole('textbox', { name: 'Name' }), 'Design');
    await user.click(within(editor).getByRole('radio', { name: 'Rose' }));
    await user.click(within(editor).getByRole('button', { name: 'Add' }));
    await user.click(screen.getByRole('button', { name: 'New project tag' }));
    editor = screen.getByRole('group', { name: 'New tag' });
    await user.type(within(editor).getByRole('textbox', { name: 'Name' }), 'design{Enter}');
    expect(
      await within(editor).findByText('Another project tag already has this name.'),
    ).toBeDefined();
    await user.click(within(editor).getByRole('button', { name: 'Cancel' }));

    expect(screen.getByRole('list', { name: 'Project tags' }).textContent).toBe('Design');
    await user.click(screen.getByRole('button', { name: 'Create project' }));

    await waitFor(() => {
      expect(onCreated).toHaveBeenCalledWith(created);
    });
    expect(sent?.tags).toEqual([{ name: 'Design', color: 'rose' }]);
  });

  it('says when a typed key is taken or not valid', async () => {
    server.use(keyCheck);
    const { user } = renderDialog();
    const key = screen.getByRole('textbox', { name: 'Project key' });

    await user.type(key, 'web');

    expect(key).toHaveProperty('value', 'WEB');
    expect(await screen.findByText('Not available')).toBeDefined();

    await user.clear(key);
    await user.type(key, '12');

    expect(await screen.findByText('Not valid')).toBeDefined();
  });

  it('shows a key taken in the meantime at the key, and other errors in the footer', async () => {
    server.use(
      keyCheck,
      http.post('*/api/v1/projects', () =>
        problem(409, 'project.limit_reached', 'You already own 100 projects, the most allowed.'),
      ),
    );
    const { user } = renderDialog();

    await user.type(screen.getByRole('textbox', { name: 'Name' }), 'One more');
    await user.click(screen.getByRole('button', { name: 'Create project' }));

    expect((await screen.findByRole('alert')).textContent).toBe(
      'You already own 100 projects, the most allowed.',
    );

    server.use(
      http.post('*/api/v1/projects', () =>
        problem(409, 'project.key_unavailable', 'This key isn’t available.'),
      ),
    );
    await user.type(screen.getByRole('textbox', { name: 'Project key' }), 'OM');
    await user.click(screen.getByRole('button', { name: 'Create project' }));

    expect(await screen.findByText('This key isn’t available.')).toBeDefined();
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('previews the description as formatted text', async () => {
    server.use(keyCheck);
    const { user } = renderDialog();

    await user.type(screen.getByRole('textbox', { name: 'Description' }), 'A **bold** plan');
    await user.click(screen.getByRole('radio', { name: 'Preview' }));

    expect(screen.getByText('bold').tagName).toBe('STRONG');
  });
});
