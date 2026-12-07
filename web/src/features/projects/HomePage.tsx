// SPDX-License-Identifier: AGPL-3.0-or-later

import type { QueryClient } from '@tanstack/react-query';
import { useSuspenseQuery } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useState } from 'react';
import { sessionQuery } from '../auth';
import { projectsQuery } from './api';
import { CreateProjectDialog } from './CreateProjectDialog';
import { HomeView } from './HomeView';
import { toProjectSummary } from './model';

/**
 * Loads what the home page shows before it opens. Cached projects are shown at once; the page
 * then refreshes them in the background.
 */
export async function loadHomePage(queryClient: QueryClient) {
  await queryClient.query({ ...projectsQuery, staleTime: 'static' });
}

/**
 * The home page of the signed-in app (requirements §13.8), with the user's projects and "New
 * project". Project invitations arrive with the Teams step, recent projects and favorites with
 * the full board, and the tasks due this week with My tasks; until then their parts stay hidden.
 */
export function HomePage() {
  const { user } = useSuspenseQuery(sessionQuery).data;
  const projects = useSuspenseQuery(projectsQuery).data;
  const [now] = useState(() => new Date());
  const [creating, setCreating] = useState(false);
  const navigate = useNavigate();

  return (
    <>
      <HomeView
        user={user}
        invitations={[]}
        recentProjects={[]}
        projects={projects.map(toProjectSummary)}
        now={now}
        onNewProject={() => {
          setCreating(true);
        }}
        onAcceptInvitation={() => undefined}
        onDeclineInvitation={() => undefined}
      />
      <CreateProjectDialog
        isOpen={creating}
        onClose={() => {
          setCreating(false);
        }}
        onCreated={(project) => {
          setCreating(false);
          void navigate({ to: '/p/$key', params: { key: project.key } });
        }}
      />
    </>
  );
}
