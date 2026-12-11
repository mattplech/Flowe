// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, RouterProvider } from '@tanstack/react-router';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { afterEach, describe, expect, it } from 'vitest';
import {
  defaultPreferences,
  handlers,
  problem,
  server,
  sourceCodeUrl,
} from '../shared/testing/server';
import { createQueryClient } from './queryClient';
import { createAppRouter, stringifySearch } from './router';

function renderApp(path: string) {
  const queryClient = createQueryClient(() => undefined);
  const router = createAppRouter(queryClient, createMemoryHistory({ initialEntries: [path] }));
  render(
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  return router;
}

describe('the app', () => {
  afterEach(() => {
    window.history.replaceState(null, '', '/');
  });

  it('shows only the setup page until setup is complete', async () => {
    server.use(handlers.status(true));

    const router = renderApp('/');

    expect(await screen.findByRole('heading', { name: 'Set up Flowe' })).toBeDefined();
    expect(router.state.location.pathname).toBe('/setup');
    expect(screen.getByRole('link', { name: 'Source code' }).getAttribute('href')).toBe(
      sourceCodeUrl,
    );
  });

  it('sends a signed-out visitor to sign in, remembering the page', async () => {
    server.use(handlers.status(false), handlers.signedOut());

    const router = renderApp('/?from=bookmark');

    expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeDefined();
    expect(router.state.location.pathname).toBe('/sign-in');
    expect(router.state.location.search).toEqual({ returnUrl: '/?from=bookmark' });
  });

  it('says where the demo accounts are listed in demo mode, and only then', async () => {
    server.use(handlers.status(false, 3, 'inviteOnly', true), handlers.signedOut());

    renderApp('/sign-in');

    expect(
      await screen.findByText(/The demo accounts and their password are in the README/),
    ).toBeDefined();
  });

  it('says nothing about demo accounts outside demo mode', async () => {
    server.use(handlers.status(false), handlers.signedOut());

    renderApp('/sign-in');

    expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeDefined();
    expect(screen.queryByText(/demo/i)).toBeNull();
  });

  it('shows the signed-in user in the app shell', async () => {
    server.use(
      handlers.status(false),
      handlers.signedIn(),
      handlers.invitations(),
      handlers.projects(),
    );

    renderApp('/');

    expect(
      await screen.findByRole('heading', { name: 'Welcome back, Jana Nováková.' }),
    ).toBeDefined();
    expect(screen.getByRole('button', { name: 'Account of Jana Nováková' }).textContent).toContain(
      'JN',
    );
  });

  it('shows the server’s message when signing in fails', async () => {
    server.use(
      handlers.status(false),
      handlers.signedOut(),
      http.post('*/api/v1/auth/sign-in', () =>
        problem(401, 'auth.sign_in_failed', 'The username or password is wrong.'),
      ),
    );
    renderApp('/sign-in');
    const user = userEvent.setup();

    await user.type(await screen.findByLabelText('Username', { exact: false }), 'jana');
    await user.type(
      screen.getByLabelText('Password', { exact: false, selector: 'input' }),
      'not the password',
    );
    await user.click(screen.getByRole('button', { name: 'Sign in' }));

    expect((await screen.findByRole('alert')).textContent).toBe(
      'The username or password is wrong.',
    );
  });

  it('signs in and returns to the page the user came from', async () => {
    let signedIn = false;
    server.use(
      handlers.status(false),
      handlers.projects(),
      handlers.invitations(),
      http.get('*/api/v1/session', () =>
        signedIn
          ? HttpResponse.json(signedInSession)
          : problem(401, 'auth.unauthenticated', 'Sign in.'),
      ),
      http.post('*/api/v1/auth/sign-in', () => {
        signedIn = true;
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const router = renderApp('/sign-in?returnUrl=%2F');
    const user = userEvent.setup();

    await user.type(await screen.findByLabelText('Username', { exact: false }), 'jana');
    await user.type(
      screen.getByLabelText('Password', { exact: false, selector: 'input' }),
      'correct horse battery staple',
    );
    await user.click(screen.getByRole('button', { name: 'Sign in' }));

    expect(
      await screen.findByRole('heading', { name: 'Welcome back, Jana Nováková.' }),
    ).toBeDefined();
    expect(router.state.location.pathname).toBe('/');
  });

  it('shows the server’s errors next to the setup fields', async () => {
    server.use(
      handlers.status(true),
      http.post('*/api/v1/setup', () =>
        problem(400, 'validation.failed', 'One or more fields are invalid.', {
          setupCode: [{ code: 'wrong_setup_code', message: 'This isn’t the setup code.' }],
          password: [
            { code: 'too_weak', message: 'This password is too easy to guess. Choose another.' },
          ],
        }),
      ),
    );
    renderApp('/setup');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Complete setup' }));

    const password = screen.getByLabelText('Password', { exact: false, selector: 'input' });
    expect(
      await screen.findByText('This password is too easy to guess. Choose another.'),
    ).toBeDefined();
    expect(password.getAttribute('aria-invalid')).toBe('true');
    expect(screen.getByText('This isn’t the setup code.')).toBeDefined();
    expect(screen.queryByRole('alert')).toBeNull();
  });

  it('shows the strength of the password while it is typed', async () => {
    server.use(handlers.status(true));
    renderApp('/setup');
    const user = userEvent.setup();
    const password = await screen.findByLabelText('Password', { exact: false, selector: 'input' });

    await user.type(password, 'testpassword123');

    const weak = await screen.findByRole('meter', { name: 'Password strength' });
    expect(weak.getAttribute('aria-valuetext')).toBe('Weak');
    expect(screen.getByText('This is similar to a commonly used password.')).toBeDefined();

    await user.clear(password);
    await user.type(password, 'analytical engine notes');

    await waitFor(() => {
      expect(
        screen.getByRole('meter', { name: 'Password strength' }).getAttribute('aria-valuetext'),
      ).toBe('Strong');
    });
    expect(screen.queryByText('This is similar to a commonly used password.')).toBeNull();
  });

  it('measures the password against the server’s threshold', async () => {
    server.use(handlers.status(true, 4));
    renderApp('/setup');
    const user = userEvent.setup();

    // zxcvbn scores it 3: good, but this server needs strong.
    await user.type(
      await screen.findByLabelText('Password', { exact: false, selector: 'input' }),
      'floweboard12',
    );

    const meter = await screen.findByRole('meter', { name: 'Password strength' });
    expect(meter.getAttribute('aria-valuetext')).toBe('Good');
    expect(screen.getByText('Flowe needs at least “Strong”.')).toBeDefined();
  });

  it('opens a project’s board at /p/{key}', async () => {
    server.use(
      handlers.status(false),
      handlers.signedIn(),
      handlers.invitations(),
      http.get('*/api/v1/projects/WEB/board', () =>
        HttpResponse.json({
          project: {
            id: 'project-web',
            key: 'WEB',
            name: 'Website relaunch',
            description: '',
            color: 'blue',
            taskCount: 0,
            memberCount: 1,
            lastChangedAt: new Date().toISOString(),
            version: 1,
            favorite: false,
          },
          columns: [
            {
              id: 'c1',
              name: 'To Do',
              color: 'blue',
              isDone: false,
              orderKey: 'a0',
              taskCount: 0,
              version: 1,
              revision: 1,
            },
            {
              id: 'c2',
              name: 'Done',
              color: 'green',
              isDone: true,
              orderKey: 'a1',
              taskCount: 0,
              version: 1,
              revision: 1,
            },
          ],
          tasks: [],
          tags: [],
          members: [
            {
              id: '0193a8a0-0000-7000-8000-000000000001',
              username: 'jana',
              displayName: 'Jana Nováková',
              avatar: null,
              role: 'viewer',
              canBeAssigned: false,
              joinedAt: '2026-12-01T09:00:00Z',
            },
          ],
          permissions: ['view'],
          sortModes: {},
        }),
      ),
      http.post('*/api/v1/projects/WEB/opened', () => {
        opened.push('WEB');
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const opened: string[] = [];

    renderApp('/p/web');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Website relaunch' }),
    ).toBeDefined();
    // Opening the board is recorded for the home page's recent projects (requirements §13.8).
    await waitFor(() => {
      expect(opened).toEqual(['WEB']);
    });
    expect(screen.getByRole('region', { name: 'Done, the done column' })).toBeDefined();
  });

  it('says when a project doesn’t exist or can’t be viewed', async () => {
    server.use(
      handlers.status(false),
      handlers.signedIn(),
      handlers.invitations(),
      http.get('*/api/v1/projects/NOPE/board', () =>
        problem(404, 'project.not_found', 'There is no such project, or you can’t view it.'),
      ),
    );

    renderApp('/p/NOPE');

    expect(await screen.findByRole('heading', { name: 'Project not found' })).toBeDefined();
    expect(screen.getByRole('link', { name: 'Back to all projects' })).toBeDefined();
  });
});

const signedInSession = {
  user: {
    id: '0193a8a0-0000-7000-8000-000000000001',
    username: 'jana',
    displayName: 'Jana Nováková',
    systemPermissions: [],
    avatar: null,
    preferences: defaultPreferences,
  },
  csrfToken: 'csrf-token',
};

describe('registration', () => {
  const lena = {
    username: 'lena',
    displayName: 'Lena Fischer',
    password: 'violet pinecone harbor',
  };

  afterEach(() => {
    window.history.replaceState(null, '', '/');
  });

  async function fillIn(user: ReturnType<typeof userEvent.setup>) {
    await user.type(await screen.findByLabelText('Username', { exact: false }), lena.username);
    await user.type(screen.getByLabelText('Display name', { exact: false }), lena.displayName);
    await user.type(
      screen.getByLabelText('Password', { exact: false, selector: 'input' }),
      lena.password,
    );
    await user.click(screen.getByRole('button', { name: 'Create account' }));
  }

  it('registers with an invite link, which stays in the address, then goes to sign-in', async () => {
    window.history.replaceState(null, '', '/register#invite=token-123');
    const checked: unknown[] = [];
    let sent: unknown;
    server.use(
      handlers.status(false),
      handlers.signedOut(),
      http.post('*/api/v1/registration/invite-check', async ({ request }) => {
        checked.push(await request.json());
        return HttpResponse.json({ usable: true });
      }),
      http.post('*/api/v1/registration', async ({ request }) => {
        sent = await request.json();
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const router = renderApp('/register');

    expect(await screen.findByText(/You’ve been invited to Flowe/)).toBeDefined();
    expect(window.location.hash).toBe('#invite=token-123');
    expect(checked).toEqual([{ token: 'token-123' }]);

    await fillIn(userEvent.setup());

    await waitFor(() => {
      expect(router.state.location.pathname).toBe('/sign-in');
    });
    expect(router.state.location.search).toEqual({ username: 'lena' });
    expect(sent).toMatchObject({ ...lena, inviteToken: 'token-123' });
  });

  it('explains that registration is by invitation only, the same for an unusable link', async () => {
    window.history.replaceState(null, '', '/register#invite=used-token');
    server.use(
      handlers.status(false),
      handlers.signedOut(),
      http.post('*/api/v1/registration/invite-check', () => HttpResponse.json({ usable: false })),
    );

    renderApp('/register');

    expect(
      await screen.findByRole('heading', { name: 'Registration is by invitation only' }),
    ).toBeDefined();
    expect(screen.queryByLabelText('Username', { exact: false })).toBeNull();
  });

  it('lets anyone register while registration is open, and says so on the sign-in page', async () => {
    let sent: unknown;
    server.use(
      handlers.status(false, 3, 'open'),
      handlers.signedOut(),
      http.post('*/api/v1/registration', async ({ request }) => {
        sent = await request.json();
        return new HttpResponse(null, { status: 204 });
      }),
    );
    renderApp('/sign-in');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('link', { name: 'Create account' }));

    expect(await screen.findByText(/Create an account on this Flowe/)).toBeDefined();
    await fillIn(user);
    await waitFor(() => {
      expect(sent).toMatchObject({ ...lena, inviteToken: null });
    });
  });

  it('offers no registration on the sign-in page while it is by invitation', async () => {
    server.use(handlers.status(false), handlers.signedOut());

    renderApp('/sign-in');

    expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeDefined();
    expect(screen.queryByRole('link', { name: 'Create account' })).toBeNull();
  });

  it('shows a taken username on its field', async () => {
    server.use(
      handlers.status(false, 3, 'open'),
      handlers.signedOut(),
      http.post('*/api/v1/registration', () =>
        problem(400, 'user.username_taken', 'One or more fields are invalid.', {
          username: [{ code: 'taken', message: 'This username is taken. Try another one.' }],
        }),
      ),
    );
    renderApp('/register');

    await fillIn(userEvent.setup());

    expect(await screen.findByText('This username is taken. Try another one.')).toBeDefined();
  });
});

describe('the admin area', () => {
  it('opens at its Invites section from the user menu, with ManageInvites', async () => {
    server.use(
      handlers.status(false),
      handlers.signedIn('Jana Nováková', ['manageInvites']),
      handlers.invitations(),
      handlers.projects(),
      http.get('*/api/v1/admin/invites', () => HttpResponse.json({ active: [], used: [] })),
    );
    const router = renderApp('/');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Account of Jana Nováková' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Admin area' }));

    expect(await screen.findByRole('heading', { name: 'Invites' })).toBeDefined();
    expect(router.state.location.pathname).toBe('/admin/invites');
    expect(screen.getByText('No active invite links')).toBeDefined();
  });

  it('sends a user without system permissions home, and offers them no admin area', async () => {
    server.use(
      handlers.status(false),
      handlers.signedIn(),
      handlers.invitations(),
      handlers.projects(),
    );
    const router = renderApp('/admin/invites');
    const user = userEvent.setup();

    expect(
      await screen.findByRole('heading', { name: 'Welcome back, Jana Nováková.' }),
    ).toBeDefined();
    expect(router.state.location.pathname).toBe('/');
    await user.click(screen.getByRole('button', { name: 'Account of Jana Nováková' }));
    expect(await screen.findByRole('menuitem', { name: 'Sign out' })).toBeDefined();
    expect(screen.queryByRole('menuitem', { name: 'Admin area' })).toBeNull();
  });
});

describe('the settings', () => {
  it('open at Profile from the user menu, and go from section to section', async () => {
    server.use(
      handlers.status(false),
      handlers.signedIn(),
      handlers.invitations(),
      handlers.projects(),
    );
    const router = renderApp('/');
    const user = userEvent.setup();

    await user.click(await screen.findByRole('button', { name: 'Account of Jana Nováková' }));
    await user.click(await screen.findByRole('menuitem', { name: 'Settings' }));

    expect(await screen.findByRole('heading', { name: 'Profile' })).toBeDefined();
    expect(router.state.location.pathname).toBe('/settings/profile');

    await user.click(screen.getByRole('link', { name: 'Regional' }));

    expect(await screen.findByRole('heading', { name: 'Regional' })).toBeDefined();
    expect(screen.getByRole('link', { name: 'Regional' }).getAttribute('aria-current')).toBe(
      'page',
    );
  });
});

describe('addresses', () => {
  it('write a parameter without a value without an equals sign, as in /p/WEB?details', () => {
    expect(stringifySearch({ details: '' })).toBe('?details');
    expect(stringifySearch({ task: 'WEB-42', settings: '' })).toBe('?task=WEB-42&settings');
  });
});
