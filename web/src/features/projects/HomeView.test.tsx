// SPDX-License-Identifier: AGPL-3.0-or-later

import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { renderWithRouter } from '../../shared/testing/withRouter';
import { HomeView, type HomeViewProps } from './HomeView';
import { sampleInvitations, sampleProjects } from './fixtures';

const alex = { id: 'user-alex', displayName: 'Alex Morgan' };

const now = new Date('2026-11-28T12:00:00Z');

async function renderHome(props: Partial<HomeViewProps> = {}) {
  const projects = sampleProjects(now, alex);
  const handlers = {
    onFavoriteChange: vi.fn(),
    onAcceptInvitation: vi.fn(),
    onDeclineInvitation: vi.fn(),
  };
  await renderWithRouter(
    <HomeView
      user={alex}
      invitations={sampleInvitations()}
      recentProjects={projects.slice(0, 4)}
      projects={projects}
      tasksDueThisWeek={7}
      now={now}
      {...handlers}
      {...props}
    />,
  );
  return handlers;
}

function grid() {
  const section = screen.getByRole('region', { name: 'All projects' });
  return within(section).queryAllByRole('article');
}

describe('the home page', () => {
  it('greets the user and says what is waiting', async () => {
    await renderHome();

    expect(
      screen.getByRole('heading', { level: 1, name: 'Welcome back, Alex Morgan.' }),
    ).toBeDefined();
    expect(
      screen.getByText('You have 5 pending invitations and 7 tasks due this week.'),
    ).toBeDefined();
  });

  it('shows invitations, recent projects and all projects', async () => {
    await renderHome();

    const invitations = screen.getByRole('region', { name: 'Project invitations' });
    expect(within(invitations).getAllByRole('article')).toHaveLength(5);
    expect(within(invitations).getByText('5 pending')).toBeDefined();
    const recent = screen.getByRole('region', { name: 'Recent projects' });
    expect(within(recent).getAllByRole('article')).toHaveLength(4);
    expect(grid()).toHaveLength(12);
  });

  it('hides the invitation and recent rows while they are empty', async () => {
    await renderHome({ invitations: [], recentProjects: [], projects: [] });

    expect(screen.queryByRole('region', { name: 'Project invitations' })).toBeNull();
    expect(screen.queryByRole('region', { name: 'Recent projects' })).toBeNull();
    expect(screen.getByText('No projects yet')).toBeDefined();
    expect(screen.queryByRole('radiogroup')).toBeNull();
  });

  it('offers "New project" only when it can be created', async () => {
    const onNewProject = vi.fn();
    await renderHome({ onNewProject });

    await userEvent.click(screen.getByRole('button', { name: 'New project' }));

    expect(onNewProject).toHaveBeenCalledOnce();
  });

  it('has no "New project" without the dialog behind it', async () => {
    await renderHome();

    expect(screen.queryByRole('button', { name: 'New project' })).toBeNull();
  });

  it('shows the owner as "You" and the number of tasks', async () => {
    await renderHome();

    const card = grid().find((article) => within(article).queryByText('Mobile App 2.0'));
    expect(card?.textContent).toContain('You · 48 tasks');
    expect(card?.textContent).toContain('Edited 18 minutes ago');
    expect(card?.textContent).toContain('2 online');
  });

  it('filters by tab and text, and says when nothing matches', async () => {
    const user = userEvent.setup();
    await renderHome();

    await user.click(screen.getByRole('radio', { name: 'Favorites' }));
    expect(grid()).toHaveLength(3);

    await user.type(
      screen.getByRole('searchbox', { name: 'Filter projects by name or key' }),
      'zzz',
    );
    expect(grid()).toHaveLength(0);
    expect(screen.getByText('No favorites here')).toBeDefined();

    await user.click(screen.getByRole('radio', { name: 'All projects' }));
    expect(screen.getByText('No projects match')).toBeDefined();
  });

  it('marks a project as a favorite', async () => {
    const handlers = await renderHome();

    await userEvent.click(
      within(screen.getByRole('region', { name: 'All projects' })).getByRole('button', {
        name: 'Favorite API Gateway Migration',
      }),
    );

    expect(handlers.onFavoriteChange).toHaveBeenCalledWith('project-API', true);
  });

  it('disables stars and leaves out the Favorites tab until favorites exist', async () => {
    await renderHome({ onFavoriteChange: undefined, tasksDueThisWeek: undefined, invitations: [] });

    const section = screen.getByRole('region', { name: 'All projects' });
    expect(within(section).queryByRole('radio', { name: 'Favorites' })).toBeNull();
    expect(
      within(section)
        .getByRole('button', { name: 'Favorite Website Redesign' })
        .hasAttribute('disabled'),
    ).toBe(true);
    expect(
      screen.getByText('A little focus. A fresh idea. Let’s make something great.'),
    ).toBeDefined();
  });

  it('accepts and declines invitations', async () => {
    const handlers = await renderHome();

    await userEvent.click(screen.getByRole('button', { name: 'Accept Brand Refresh 2027' }));
    await userEvent.click(screen.getByRole('button', { name: 'Decline Partner Portal' }));

    expect(handlers.onAcceptInvitation).toHaveBeenCalledWith('invitation-BR');
    expect(handlers.onDeclineInvitation).toHaveBeenCalledWith('invitation-PR');
  });

  it('links each project card to its board', async () => {
    await renderHome();

    const link = within(screen.getByRole('region', { name: 'All projects' })).getByRole('link', {
      name: 'Website Redesign',
    });
    expect(link.getAttribute('href')).toBe('/p/WEB');
  });
});
