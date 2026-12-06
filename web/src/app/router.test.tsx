// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClientProvider } from '@tanstack/react-query';
import { createMemoryHistory, RouterProvider } from '@tanstack/react-router';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { describe, expect, it } from 'vitest';
import { handlers, problem, server, sourceCodeUrl } from '../shared/testing/server';
import { createQueryClient } from './queryClient';
import { createAppRouter } from './router';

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

  it('shows the signed-in user in the app shell', async () => {
    server.use(handlers.status(false), handlers.signedIn(), handlers.projects());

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
          permissions: ['view'],
        }),
      ),
    );

    renderApp('/p/web');

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Website relaunch' }),
    ).toBeDefined();
    expect(screen.getByRole('region', { name: 'Done, the done column' })).toBeDefined();
  });

  it('says when a project doesn’t exist or can’t be viewed', async () => {
    server.use(
      handlers.status(false),
      handlers.signedIn(),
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
  },
  csrfToken: 'csrf-token',
};
