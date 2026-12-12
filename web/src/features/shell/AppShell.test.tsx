// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import {
  createMemoryHistory,
  createRootRoute,
  createRoute,
  createRouter,
  Outlet,
  RouterProvider,
} from '@tanstack/react-router';
import { act, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse, type JsonBodyType } from 'msw';
import { Suspense } from 'react';
import { describe, expect, it } from 'vitest';
import { handlers, server } from '../../shared/testing/server';
import { AppShell } from './AppShell';

const owner = { id: 'user-jana', username: 'jana', displayName: 'Jana Nováková' };

function project(key: string, name: string) {
  return {
    id: `project-${key}`,
    key,
    name,
    color: 'blue',
    tags: [],
    owner,
    taskCount: 3,
    lastChangedAt: '2026-12-03T10:00:00+01:00',
    favorite: false,
  };
}

const projects = [
  project('WEB', 'Website Relaunch'),
  project('API', 'API Gateway Migration'),
  project('HP', 'Hiring Pipeline'),
];

/** The app shell around a home page and a board page, at the given address. */
async function renderShell(path: string, userProjects: JsonBodyType[] = projects) {
  server.use(
    handlers.status(false),
    handlers.signedIn(),
    handlers.invitations(),
    handlers.projects(userProjects),
  );
  const root = createRootRoute({
    component: () => (
      <Suspense>
        <AppShell>
          <Outlet />
        </AppShell>
      </Suspense>
    ),
  });
  const router = createRouter({
    routeTree: root.addChildren([
      createRoute({ getParentRoute: () => root, path: '/', component: () => <h1>Home</h1> }),
      createRoute({ getParentRoute: () => root, path: '/p/$key', component: () => <h1>Board</h1> }),
    ]),
    history: createMemoryHistory({ initialEntries: [path] }),
  });
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  await act(() => router.load());
  render(
    <QueryClientProvider client={queryClient}>
      <RouterProvider router={router} />
    </QueryClientProvider>,
  );
  const menuButton = await screen.findByRole('button', { name: 'Navigation menu' });
  return { router, menuButton, user: userEvent.setup() };
}

function menu() {
  return screen.getByRole('navigation', { name: 'Navigation menu' });
}

function projectNames() {
  return within(menu())
    .getAllByRole('link')
    .map((link) => link.textContent);
}

describe('the navigation menu', () => {
  it('opens from the menu button with the user’s projects, by name, the open one marked', async () => {
    const { menuButton, user } = await renderShell('/p/HP');
    expect(menuButton.getAttribute('aria-expanded')).toBe('false');

    await user.click(menuButton);

    expect(menuButton.getAttribute('aria-expanded')).toBe('true');
    expect(menuButton.getAttribute('aria-controls')).toBe(menu().id);
    expect(await within(menu()).findByRole('link', { name: /Hiring Pipeline/ })).toBeDefined();
    expect(projectNames()).toEqual([
      'API Gateway Migration API',
      'Hiring Pipeline HP',
      'Website Relaunch WEB',
    ]);
    expect(
      within(menu()).getByRole('link', { name: 'Hiring Pipeline HP' }).getAttribute('aria-current'),
    ).toBe('page');
    expect(within(menu()).getByText('3')).toBeDefined();
    expect(document.activeElement).toBe(menu());
    // The page and the footer beside the panel can't be used while it is open; the header can.
    expect(screen.getByRole('main').hasAttribute('inert')).toBe(true);
    expect(screen.getByRole('contentinfo').closest('[inert]')).not.toBeNull();
    // Each project has a star; My tasks arrives with a later step and is hidden.
    const star = within(menu()).getByRole('button', { name: 'Favorite Hiring Pipeline' });
    expect(star.hasAttribute('disabled')).toBe(false);
    expect(star.getAttribute('aria-pressed')).toBe('false');
    expect(within(menu()).queryByRole('button', { name: 'My tasks' })).toBeNull();

    await user.click(menuButton);

    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
    expect(menu().hasAttribute('data-open')).toBe(false);
    expect(screen.getByRole('main').hasAttribute('inert')).toBe(false);
  });

  it('narrows the projects by name or key, and says when nothing matches', async () => {
    const { menuButton, user } = await renderShell('/');
    await user.click(menuButton);
    const filter = within(menu()).getByRole('searchbox', { name: 'Filter projects' });
    await within(menu()).findByRole('link', { name: /Hiring Pipeline/ });

    await user.type(filter, 'web');
    expect(projectNames()).toEqual(['Website Relaunch WEB']);
    expect(within(menu()).getByText('1')).toBeDefined();

    await user.clear(filter);
    await user.type(filter, 'xyz');
    expect(within(menu()).queryAllByRole('link')).toEqual([]);
    expect(
      within(menu()).getByText('No projects or invitations match', { exact: false }),
    ).toBeDefined();
  });

  it('closes with Escape once the filter is empty, returning focus to the menu button', async () => {
    const { menuButton, user } = await renderShell('/');
    await user.click(menuButton);
    const filter = within(menu()).getByRole<HTMLInputElement>('searchbox', {
      name: 'Filter projects',
    });
    await user.type(filter, 'web');

    await user.keyboard('{Escape}');
    expect(filter.value).toBe('');
    expect(menuButton.getAttribute('aria-expanded')).toBe('true');

    await user.keyboard('{Escape}');
    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
    expect(document.activeElement).toBe(menuButton);
  });

  it('starts with an empty filter each time it opens', async () => {
    const { menuButton, user } = await renderShell('/');
    await user.click(menuButton);
    await user.type(within(menu()).getByRole('searchbox', { name: 'Filter projects' }), 'web');

    await user.click(menuButton);
    await user.click(menuButton);

    expect(
      within(menu()).getByRole<HTMLInputElement>('searchbox', { name: 'Filter projects' }).value,
    ).toBe('');
    expect(projectNames()).toHaveLength(3);
  });

  it('opens a project’s board and closes', async () => {
    const { router, menuButton, user } = await renderShell('/');
    await user.click(menuButton);

    await user.click(await within(menu()).findByRole('link', { name: 'Hiring Pipeline HP' }));

    expect(router.state.location.pathname).toBe('/p/HP');
    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
  });

  it('stars a project, which keeps its place until the menu opens again', async () => {
    const starred: string[] = [];
    server.use(
      http.put('*/api/v1/projects/:key/favorite', ({ params }) => {
        starred.push(String(params.key));
        return new HttpResponse(null, { status: 204 });
      }),
    );
    const { menuButton, user } = await renderShell('/');
    await user.click(menuButton);
    const before = projectNames();

    const star = within(menu()).getByRole('button', { name: 'Favorite Hiring Pipeline' });
    await user.click(star);

    expect(star.getAttribute('aria-pressed')).toBe('true');
    expect(starred).toEqual(['HP']);
    expect(projectNames()).toEqual(before);
    await user.click(menuButton);
    await user.click(menuButton);
    expect(projectNames()[0]).toBe('Hiring Pipeline HP');
  });

  it('closes on a click outside it', async () => {
    const { menuButton, user } = await renderShell('/');
    await user.click(menuButton);
    await within(menu()).findByRole('link', { name: /Hiring Pipeline/ });

    await user.click(screen.getByRole('link', { name: 'Flowe' }));

    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
  });

  it('opens "New project" in its place', async () => {
    const { menuButton, user } = await renderShell('/');
    await user.click(menuButton);

    await user.click(within(menu()).getByRole('button', { name: 'New project' }));

    expect(menuButton.getAttribute('aria-expanded')).toBe('false');
    expect(await screen.findByRole('dialog', { name: 'New project' })).toBeDefined();
  });

  it('points to creating a project while the user has none', async () => {
    const { menuButton, user } = await renderShell('/', []);

    await user.click(menuButton);

    expect(
      await within(menu()).findByText('You aren’t a member of any project yet.', { exact: false }),
    ).toBeDefined();
  });
});
