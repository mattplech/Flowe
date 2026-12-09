// SPDX-License-Identifier: AGPL-3.0-or-later

import type { QueryClient } from '@tanstack/react-query';
import { useQuery, useSuspenseQuery } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useState } from 'react';
import { sessionQuery } from '../auth';
import { projectsQuery } from './api';
import { CreateProjectDialog } from './CreateProjectDialog';
import { HomeView } from './HomeView';
import { LeaveProjectDialog } from './LeaveProjectDialog';
import { ownInvitationsQuery, useAcceptInvitation, useDeclineInvitation } from './membersApi';
import { toInvitationSummary, toProjectSummary, type ProjectSummary } from './model';

/**
 * Loads what the home page shows before it opens. Cached projects are shown at once; the page
 * then refreshes them in the background.
 */
export async function loadHomePage(queryClient: QueryClient) {
  await Promise.all([
    queryClient.query({ ...projectsQuery, staleTime: 'static' }),
    queryClient.query({ ...ownInvitationsQuery, staleTime: 'static' }),
  ]);
}

/**
 * The home page of the signed-in app (requirements §13.8), with the user's pending project
 * invitations, which they accept or decline here, their projects and "New project". Recent projects
 * and favorites arrive with the full board, and the tasks due this week with My tasks; until then
 * their parts stay hidden.
 */
export function HomePage() {
  const { user } = useSuspenseQuery(sessionQuery).data;
  const projects = useSuspenseQuery(projectsQuery).data;
  const [now] = useState(() => new Date());
  const invitations = useQuery(ownInvitationsQuery).data ?? [];
  const [creating, setCreating] = useState(false);
  const [leaving, setLeaving] = useState<ProjectSummary>();
  const navigate = useNavigate();
  const accept = useAcceptInvitation();
  const decline = useDeclineInvitation();

  return (
    <>
      <HomeView
        user={user}
        invitations={invitations.map(toInvitationSummary)}
        recentProjects={[]}
        projects={projects.map(toProjectSummary)}
        now={now}
        onNewProject={() => {
          setCreating(true);
        }}
        onAcceptInvitation={(invitationId) => {
          accept.mutate(invitationId);
        }}
        onDeclineInvitation={(invitationId) => {
          decline.mutate(invitationId);
        }}
        onLeaveProject={setLeaving}
      />
      {leaving !== undefined && (
        <LeaveProjectDialog
          project={leaving}
          onClose={() => {
            setLeaving(undefined);
          }}
          onLeft={() => {
            setLeaving(undefined);
          }}
        />
      )}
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
