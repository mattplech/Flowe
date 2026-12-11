// SPDX-License-Identifier: AGPL-3.0-or-later

import type { QueryClient } from '@tanstack/react-query';
import { useQuery, useQueryClient, useSuspenseQuery } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useState } from 'react';
import { UndoPopups } from '../../shared/ui';
import { sessionQuery } from '../auth';
import { projectsQuery, useSetFavorite } from './api';
import { CreateProjectDialog } from './CreateProjectDialog';
import { HomeView } from './HomeView';
import { LeaveProjectDialog } from './LeaveProjectDialog';
import { MembersDialog } from './MembersDialog';
import { ownInvitationsQuery, useAcceptInvitation, useDeclineInvitation } from './membersApi';
import { toInvitationSummary, toProjectSummary, type ProjectSummary } from './model';
import { ProjectDetailsDialog } from './ProjectDetailsDialog';
import { listRecentProjects } from './projectList';
import { ProjectSettingsDialog } from './ProjectSettingsDialog';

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
 * invitations, which they accept or decline here, their projects and "New project". A card's options
 * menu opens Project details and the project settings over the page, and leaves the project. Its
 * star marks the project as a favorite; the projects opened most recently come under "Pick up
 * where you left off". The tasks due this week arrive with My tasks; until then they stay hidden.
 */
export function HomePage() {
  const { user } = useSuspenseQuery(sessionQuery).data;
  const projects = useSuspenseQuery(projectsQuery).data.map(toProjectSummary);
  const [now] = useState(() => new Date());
  const invitations = useQuery(ownInvitationsQuery).data ?? [];
  const [creating, setCreating] = useState(false);
  const [leaving, setLeaving] = useState<ProjectSummary>();
  const [open, setOpen] = useState<{
    project: ProjectSummary;
    dialog: 'details' | 'settings' | 'members';
  }>();
  const closeOpen = () => {
    setOpen(undefined);
  };
  const navigate = useNavigate();
  const queryClient = useQueryClient();
  const accept = useAcceptInvitation();
  const decline = useDeclineInvitation();
  const setFavorite = useSetFavorite();

  return (
    <>
      <HomeView
        user={user}
        invitations={invitations.map(toInvitationSummary)}
        recentProjects={listRecentProjects(projects)}
        projects={projects}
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
        onFavoriteChange={(projectId, favorite) => {
          const project = projects.find((candidate) => candidate.id === projectId);
          if (project !== undefined) {
            setFavorite(project.key, favorite);
          }
        }}
        onLeaveProject={setLeaving}
        onOpenProject={(project, dialog) => {
          if (dialog === 'activity') {
            // The log opens over the board (requirements §10.1).
            void navigate({
              to: '/p/$key',
              params: { key: project.key },
              search: { activity: '' },
            });
          } else {
            setOpen({ project, dialog });
          }
        }}
      />
      {open?.dialog === 'details' && (
        <ProjectDetailsDialog
          project={open.project}
          onClose={closeOpen}
          onOpenSettings={() => {
            setOpen({ ...open, dialog: 'settings' });
          }}
          onOpenMembers={() => {
            setOpen({ ...open, dialog: 'members' });
          }}
        />
      )}
      {open?.dialog === 'settings' && (
        <ProjectSettingsDialog
          project={open.project}
          currentUserId={user.id}
          onClose={closeOpen}
          onSaved={() => {
            setOpen({ ...open, dialog: 'details' });
          }}
          onOwnershipTransferred={closeOpen}
          onDeleted={closeOpen}
        />
      )}
      {open?.dialog === 'members' && (
        <MembersDialog
          project={open.project}
          currentUserId={user.id}
          canManage={open.project.permissions.includes('manageMembers')}
          onClose={closeOpen}
          onChanged={() => void queryClient.invalidateQueries({ queryKey: projectsQuery.queryKey })}
        />
      )}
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
      {/* Deleting a project tag in the settings waits for its "Undo" popup (requirements §7.1). */}
      <UndoPopups />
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
