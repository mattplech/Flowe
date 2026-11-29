// SPDX-License-Identifier: AGPL-3.0-or-later

import { useSuspenseQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { sessionQuery } from '../auth';
import { HomeView } from './HomeView';
import { placeholderInvitations, placeholderProjects } from './placeholders';

/**
 * The home page of the signed-in app (requirements §13.8).
 *
 * Until the API serves projects, it shows placeholder projects and invitations, so the page can
 * be seen as designed. Favorites, accepting and declining change them in memory only, and "New
 * project" does nothing yet. The first demo replaces the placeholders with its project endpoints;
 * invitations follow with the Teams step, and the tasks due this week with My tasks.
 */
export function HomePage() {
  const { user } = useSuspenseQuery(sessionQuery).data;
  const [now] = useState(() => new Date());
  const [projects, setProjects] = useState(() => placeholderProjects(now, user));
  const [invitations, setInvitations] = useState(placeholderInvitations);

  const setFavorite = (projectId: string, favorite: boolean) => {
    setProjects((current) =>
      current.map((project) => (project.id === projectId ? { ...project, favorite } : project)),
    );
  };
  const dismiss = (invitationId: string) => {
    setInvitations((current) => current.filter((invitation) => invitation.id !== invitationId));
  };

  return (
    <HomeView
      user={user}
      invitations={invitations}
      recentProjects={projects.slice(0, 4)}
      projects={projects}
      tasksDueThisWeek={7}
      now={now}
      onNewProject={() => undefined}
      onFavoriteChange={setFavorite}
      onAcceptInvitation={dismiss}
      onDeclineInvitation={dismiss}
    />
  );
}
