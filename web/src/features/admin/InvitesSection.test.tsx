// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { Suspense } from 'react';
import { describe, expect, it } from 'vitest';
import { ReauthenticationProvider } from '../auth';
import { handlers, problem, server } from '../../shared/testing/server';
import type { InviteList } from './api';
import { InvitesSection } from './InvitesSection';

const alex = {
  id: '0193a8a0-0000-7000-8000-0000000000a1',
  username: 'alex',
  displayName: 'Alex Morgan',
};
const lena = {
  id: '0193a8a0-0000-7000-8000-0000000000a2',
  username: 'lena',
  displayName: 'Lena Fischer',
};

const invites: InviteList = {
  active: [
    {
      id: 'invite-1',
      createdBy: alex,
      createdAt: '2026-12-07T10:00:00+01:00',
      expiresAt: '2099-12-14T10:00:00+01:00',
    },
  ],
  used: [
    {
      id: 'invite-0',
      usedBy: lena,
      usedAt: '2026-12-05T09:12:00+01:00',
      createdBy: alex,
      createdAt: '2026-12-01T09:00:00+01:00',
    },
  ],
};

function renderSection(list: InviteList = invites) {
  server.use(
    handlers.signedIn('Jana Nováková', ['manageInvites']),
    http.get('*/api/v1/admin/invites', () => HttpResponse.json(list)),
  );
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={queryClient}>
      <Suspense>
        <ReauthenticationProvider>
          <InvitesSection />
        </ReauthenticationProvider>
      </Suspense>
    </QueryClientProvider>,
  );
  return userEvent.setup();
}

const created = {
  id: 'invite-2',
  url: 'https://flowe.example.com/register#invite=abcdef',
  expiresAt: '2026-12-16T10:00:00+01:00',
};

describe('the Invites section', () => {
  it('lists active links, and used ones with who used them', async () => {
    const user = renderSection();

    const active = await screen.findByRole('table', { name: 'Active invite links' });
    expect(within(active).getByText('Alex Morgan')).toBeDefined();
    expect(within(active).getByText('Dec 7, 2026')).toBeDefined();

    await user.click(screen.getByRole('radio', { name: 'Used · 1' }));

    const used = screen.getByRole('table', { name: 'Used invite links' });
    expect(within(used).getByText('Lena Fischer')).toBeDefined();
    expect(within(used).getByText('@lena')).toBeDefined();
    expect(within(used).getByText('Dec 5, 2026, 09:12')).toBeDefined();
  });

  it('says when there are no active links', async () => {
    renderSection({ active: [], used: [] });

    expect(await screen.findByText('No active invite links')).toBeDefined();
  });

  it('asks for the password when the server needs it, then creates the link', async () => {
    let attempts = 0;
    let password: unknown;
    server.use(
      http.post('*/api/v1/admin/invites', async ({ request }) => {
        attempts += 1;
        expect(await request.json()).toEqual({ expiresInDays: 7 });
        return attempts === 1
          ? problem(403, 'auth.reauthentication_required', 'Confirm it’s you.')
          : HttpResponse.json(created, { status: 201 });
      }),
      http.post('*/api/v1/session/reauthenticate', async ({ request }) => {
        password = await request.json();
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const user = renderSection();

    await user.click(await screen.findByRole('button', { name: 'Create invite link' }));
    await user.click(await screen.findByRole('button', { name: 'Create link' }));

    const confirm = await screen.findByRole('dialog', { name: 'Confirm it’s you' });
    expect(within(confirm).getByText(/Creating an invite link needs your password/)).toBeDefined();
    expect(within(confirm).getByText(/Signed in as/).textContent).toContain('(@jana)');
    await user.type(
      within(confirm).getByLabelText('Password', { exact: false, selector: 'input' }),
      'secret',
    );
    await user.click(within(confirm).getByRole('button', { name: 'Confirm' }));

    const done = await screen.findByRole('dialog', { name: 'Invite link created' });
    expect(within(done).getByRole<HTMLInputElement>('textbox', { name: 'Invite link' }).value).toBe(
      created.url,
    );
    expect(within(done).getByText('Works once. Expires on Dec 16, 2026.')).toBeDefined();
    expect(password).toEqual({ password: 'secret' });
    expect(attempts).toBe(2);
  });

  it('shows a wrong password in the dialog, and a cancelled confirmation creates nothing', async () => {
    server.use(
      http.post('*/api/v1/admin/invites', () =>
        problem(403, 'auth.reauthentication_required', 'Confirm it’s you.'),
      ),
      http.post('*/api/v1/session/reauthenticate', () =>
        problem(400, 'validation.failed', 'One or more fields are invalid.', {
          password: [{ code: 'wrong_password', message: 'Wrong password. Try again.' }],
        }),
      ),
    );
    const user = renderSection();

    await user.click(await screen.findByRole('button', { name: 'Create invite link' }));
    await user.click(await screen.findByRole('button', { name: 'Create link' }));
    const confirm = await screen.findByRole('dialog', { name: 'Confirm it’s you' });
    await user.type(
      within(confirm).getByLabelText('Password', { exact: false, selector: 'input' }),
      'wrong',
    );
    await user.click(within(confirm).getByRole('button', { name: 'Confirm' }));

    expect(await within(confirm).findByText('Wrong password. Try again.')).toBeDefined();

    await user.click(within(confirm).getByRole('button', { name: 'Cancel' }));

    await waitFor(() => {
      expect(screen.queryByRole('dialog', { name: 'Confirm it’s you' })).toBeNull();
    });
    const createDialog = screen.getByRole('dialog', { name: 'Create invite link' });
    expect(within(createDialog).queryByRole('alert')).toBeNull();
  });

  it('revokes a link after confirmation', async () => {
    let revoked: string | undefined;
    server.use(
      http.delete('*/api/v1/admin/invites/:id', ({ params }) => {
        revoked = String(params.id);
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const user = renderSection();

    await user.click(
      await screen.findByRole('button', {
        name: 'Revoke the link Alex Morgan created on Dec 7, 2026',
      }),
    );
    const confirm = await screen.findByRole('dialog', { name: 'Revoke this invite link?' });
    expect(confirm.textContent).toContain('Nobody can create an account with it any more.');
    await user.click(within(confirm).getByRole('button', { name: 'Revoke' }));

    await waitFor(() => {
      expect(revoked).toBe('invite-1');
    });
    await waitFor(() => {
      expect(screen.queryByRole('dialog', { name: 'Revoke this invite link?' })).toBeNull();
    });
  });
});
