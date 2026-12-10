// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { describe, expect, it, vi } from 'vitest';
import { server } from '../../shared/testing/server';
import { MembersDialog } from './MembersDialog';
import type { Member, PendingInvitation, RoleName } from './membersApi';

const project = { key: 'WEB', name: 'Website relaunch', color: 'blue' as const };

function member(id: string, displayName: string, role: RoleName): Member {
  return {
    id,
    username: id,
    displayName,
    avatar: null,
    role,
    canBeAssigned: role !== 'viewer',
    joinedAt: '2026-12-01T09:00:00+01:00',
  };
}

const members = [
  member('jana', 'Jana Petrova', 'owner'),
  member('alex', 'Alex Morgan', 'admin'),
  member('mira', 'Mira Kowalski', 'admin'),
  member('tom', 'Tom Reyes', 'member'),
  member('sofia', 'Sofia Ortiz', 'viewer'),
];

const invitations: PendingInvitation[] = [
  {
    id: 'invitation-lena',
    user: { id: 'lena', username: 'lena', displayName: 'Lena Fischer', avatar: null },
    role: 'viewer',
    invitedBy: { id: 'alex', username: 'alex', displayName: 'Alex Morgan' },
    invitedAt: '2026-12-07T09:00:00+01:00',
  },
  {
    id: 'invitation-priya',
    user: { id: 'priya', username: 'priya', displayName: 'Priya Nair', avatar: null },
    role: 'admin',
    invitedBy: { id: 'jana', username: 'jana', displayName: 'Jana Petrova' },
    invitedAt: '2026-12-04T09:00:00+01:00',
  },
];

function serve() {
  server.use(
    http.get('*/api/v1/projects/WEB/members', () => HttpResponse.json(members)),
    http.get('*/api/v1/projects/WEB/invitations', () => HttpResponse.json(invitations)),
  );
}

function open(currentUserId: string, canManage: boolean, startWithInvite = false) {
  const onChanged = vi.fn();
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={queryClient}>
      <MembersDialog
        project={project}
        currentUserId={currentUserId}
        canManage={canManage}
        startWithInvite={startWithInvite}
        onClose={vi.fn()}
        onChanged={onChanged}
      />
    </QueryClientProvider>,
  );
  return { user: userEvent.setup(), onChanged };
}

describe('the Members dialog', () => {
  it('lets an Admin change only the people ranked below them, and shows pending invitations', async () => {
    serve();
    open('alex', true);

    expect(await screen.findByRole('button', { name: 'Role of Tom Reyes: Member' })).toBeDefined();
    expect(screen.getByRole('button', { name: 'Role of Sofia Ortiz: Viewer' })).toBeDefined();
    expect(screen.queryByRole('button', { name: /Role of Mira Kowalski/ })).toBeNull();
    expect(screen.queryByRole('button', { name: /Role of Jana Petrova/ })).toBeNull();
    expect(screen.getByText('You')).toBeDefined();
    expect(
      await screen.findByRole('button', { name: 'Role of Lena Fischer: Viewer' }),
    ).toBeDefined();
    // An invitation that offers Admin outranks an Admin: it is shown, but not changed.
    expect(screen.getByText('Priya Nair')).toBeDefined();
    expect(screen.queryByRole('button', { name: /Role of Priya Nair/ })).toBeNull();
  });

  it('shows members only, without controls, to someone without ManageMembers', async () => {
    serve();
    open('sofia', false);

    expect(await screen.findByText('Tom Reyes')).toBeDefined();
    expect(screen.queryByRole('button', { name: /Role of/ })).toBeNull();
    expect(screen.queryByRole('button', { name: 'Invite' })).toBeNull();
    expect(screen.queryByText('Pending invitations')).toBeNull();
  });

  it('asks before making a member a Viewer, who loses their assignments', async () => {
    serve();
    let sent: unknown;
    server.use(
      http.patch('*/api/v1/projects/WEB/members/tom', async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json(member('tom', 'Tom Reyes', 'viewer'));
      }),
    );
    const { user, onChanged } = open('alex', true);

    await user.click(await screen.findByRole('button', { name: 'Role of Tom Reyes: Member' }));
    await user.click(screen.getByRole('menuitem', { name: 'Viewer' }));
    const dialog = await screen.findByRole('dialog', { name: 'Make Tom Reyes a Viewer?' });
    expect(sent).toBeUndefined();
    await user.click(within(dialog).getByRole('button', { name: 'Make Viewer' }));

    await waitFor(() => {
      expect(onChanged).toHaveBeenCalled();
    });
    expect(sent).toEqual({ role: 'viewer' });
  });

  it('asks before removing a member', async () => {
    serve();
    let removed = false;
    server.use(
      http.delete('*/api/v1/projects/WEB/members/tom', () => {
        removed = true;
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { user } = open('alex', true);

    await user.click(await screen.findByRole('button', { name: 'Role of Tom Reyes: Member' }));
    await user.click(screen.getByRole('menuitem', { name: 'Remove from project' }));
    const dialog = await screen.findByRole('dialog', {
      name: 'Remove Tom Reyes from the project?',
    });
    await user.click(within(dialog).getByRole('button', { name: 'Remove' }));

    await waitFor(() => {
      expect(removed).toBe(true);
    });
  });

  it('invites someone found by name with the chosen role', async () => {
    serve();
    let sent: unknown;
    server.use(
      http.get('*/api/v1/projects/WEB/invitees', () =>
        HttpResponse.json([
          {
            user: { id: 'tom', username: 'tom', displayName: 'Tom Reyes', avatar: null },
            status: 'member',
          },
          {
            user: { id: 'anton', username: 'anton', displayName: 'Anton Novak', avatar: null },
            status: 'available',
          },
        ]),
      ),
      http.post('*/api/v1/projects/WEB/invitations', async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json(invitations[0], { status: 201 });
      }),
    );
    const { user, onChanged } = open('alex', true, true);

    expect(await screen.findByText('Type a name or username to find people.')).toBeDefined();
    await user.type(screen.getByRole('searchbox', { name: 'Search by name or username' }), 'an');
    expect(await screen.findByText('Already a member')).toBeDefined();
    expect(screen.getByRole('button', { name: 'Send invitation' }).hasAttribute('disabled')).toBe(
      true,
    );

    await user.click(screen.getByRole('option', { name: /Anton Novak/ }));
    await user.click(screen.getByRole('button', { name: 'Send invitation' }));

    await waitFor(() => {
      expect(onChanged).toHaveBeenCalled();
    });
    expect(sent).toEqual({ userId: 'anton', role: 'viewer' });
    expect(await screen.findByRole('heading', { name: 'Members' })).toBeDefined();
  });
});
