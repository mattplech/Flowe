// SPDX-License-Identifier: AGPL-3.0-or-later

import { useId, useState } from 'react';
import {
  Button,
  ClockIcon,
  FilterTabs,
  InboxIcon,
  PlusIcon,
  SearchField,
  Select,
  SortIcon,
  VisuallyHidden,
  type AvatarUser,
} from '../../shared/ui';
import { CardRow, CardRowItem } from './CardRow';
import styles from './HomeView.module.css';
import { InvitationCard } from './InvitationCard';
import type { ProjectInvitationSummary, ProjectSummary } from './model';
import { ProjectCard } from './ProjectCard';
import { listProjects, type ProjectFilter, type ProjectSort } from './projectList';
import { homeSummary } from './text';

const filterTabs: { id: ProjectFilter; label: string }[] = [
  { id: 'all', label: 'All projects' },
  { id: 'owned', label: 'Owned by me' },
  { id: 'shared', label: 'Shared with me' },
  { id: 'favorites', label: 'Favorites' },
];

const sortOptions: { id: ProjectSort; label: string }[] = [
  { id: 'lastEdited', label: 'Last edited' },
  { id: 'name', label: 'Name' },
];

export interface HomeViewProps {
  user: AvatarUser;
  invitations: readonly ProjectInvitationSummary[];
  recentProjects: readonly ProjectSummary[];
  projects: readonly ProjectSummary[];
  /** Without it, the greeting doesn't count tasks: My tasks arrives with a later step. */
  tasksDueThisWeek?: number | undefined;
  now: Date;
  /** Without it, "New project" isn't offered. */
  onNewProject?: (() => void) | undefined;
  /** Without it, stars are disabled and there is no Favorites tab: favorites arrive with a later step. */
  onFavoriteChange?: ((projectId: string, favorite: boolean) => void) | undefined;
  onAcceptInvitation: (invitationId: string) => void;
  onDeclineInvitation: (invitationId: string) => void;
  /** "Leave project" in the options menu of projects the user doesn't own (requirements §7.4). */
  onLeaveProject?: ((project: ProjectSummary) => void) | undefined;
  /** Project details and Project settings in the options menu (requirements §7.1). */
  onOpenProject?: ((project: ProjectSummary, dialog: 'details' | 'settings') => void) | undefined;
}

/**
 * The home page (requirements §13.8): a greeting with what is waiting for the user, their pending
 * project invitations and recently opened projects, each in a row that is hidden while empty, and
 * all their projects, which can be filtered and sorted.
 */
export function HomeView(props: HomeViewProps) {
  const { user, invitations, recentProjects, now, onNewProject } = props;

  return (
    <div className={styles.page}>
      <div className={styles.content}>
        <div className={styles.sections}>
          <div className={styles.welcome}>
            <div className={styles.greeting}>
              <h1 className={styles.title}>
                Welcome back, <bdi>{user.displayName}</bdi>.
              </h1>
              <p className={styles.summary}>
                {homeSummary(invitations.length, props.tasksDueThisWeek)}
              </p>
            </div>
            {onNewProject !== undefined && (
              <Button className={styles.newProject} onPress={onNewProject}>
                <PlusIcon size={18} />
                New project
              </Button>
            )}
          </div>

          {invitations.length > 0 && (
            <CardRow
              icon={<InboxIcon size={18} />}
              title="Project invitations"
              meta={`${String(invitations.length)} pending`}
            >
              {invitations.map((invitation) => (
                <CardRowItem key={invitation.id}>
                  <InvitationCard
                    invitation={invitation}
                    onAccept={() => {
                      props.onAcceptInvitation(invitation.id);
                    }}
                    onDecline={() => {
                      props.onDeclineInvitation(invitation.id);
                    }}
                  />
                </CardRowItem>
              ))}
            </CardRow>
          )}

          {recentProjects.length > 0 && (
            <CardRow
              icon={<ClockIcon size={18} />}
              title="Recent projects"
              meta="Pick up where you left off"
            >
              {recentProjects.map((project) => (
                <CardRowItem key={project.id}>
                  <ProjectCard
                    project={project}
                    userId={user.id}
                    now={now}
                    onFavoriteChange={favoriteHandler(props.onFavoriteChange, project.id)}
                    onOpen={openHandler(props.onOpenProject, project)}
                    onLeave={leaveHandler(props.onLeaveProject, project)}
                  />
                </CardRowItem>
              ))}
            </CardRow>
          )}

          <AllProjects {...props} />
        </div>
      </div>
    </div>
  );
}

function AllProjects({
  user,
  projects,
  now,
  onFavoriteChange,
  onLeaveProject,
  onOpenProject,
}: HomeViewProps) {
  const headingId = useId();
  const [filter, setFilter] = useState<ProjectFilter>('all');
  const [text, setText] = useState('');
  const [sort, setSort] = useState<ProjectSort>('lastEdited');
  const shown = listProjects(projects, { filter, text, sort, userId: user.id });
  const tabs =
    onFavoriteChange === undefined
      ? filterTabs.filter((tab) => tab.id !== 'favorites')
      : filterTabs;

  return (
    <section className={styles.section} aria-labelledby={headingId}>
      <div className={styles.allHeading}>
        <h2 id={headingId} className={styles.allTitle}>
          All projects
        </h2>
        <span className={styles.count}>
          {projects.length}
          <VisuallyHidden> projects</VisuallyHidden>
        </span>
      </div>
      {projects.length > 0 && (
        <div className={styles.toolbar}>
          <FilterTabs aria-label="Show projects" tabs={tabs} value={filter} onChange={setFilter} />
          <div className={styles.toolbarActions}>
            <SearchField
              aria-label="Filter projects by name or key"
              placeholder="Filter projects…"
              value={text}
              onChange={setText}
              className={styles.filter}
            />
            <Select
              aria-label="Sort projects"
              options={sortOptions}
              value={sort}
              onChange={setSort}
              icon={<SortIcon size={16} />}
              className={styles.sort}
            />
          </div>
        </div>
      )}
      {shown.length > 0 ? (
        <ul className={styles.grid}>
          {shown.map((project) => (
            <li key={project.id} className={styles.gridItem}>
              <ProjectCard
                project={project}
                userId={user.id}
                now={now}
                onFavoriteChange={favoriteHandler(onFavoriteChange, project.id)}
                onOpen={openHandler(onOpenProject, project)}
                onLeave={leaveHandler(onLeaveProject, project)}
              />
            </li>
          ))}
        </ul>
      ) : (
        <EmptyProjects hasProjects={projects.length > 0} filter={filter} />
      )}
    </section>
  );
}

function openHandler(
  onOpenProject: HomeViewProps['onOpenProject'],
  project: ProjectSummary,
): ((dialog: 'details' | 'settings') => void) | undefined {
  return onOpenProject === undefined
    ? undefined
    : (dialog) => {
        onOpenProject(project, dialog);
      };
}

function leaveHandler(
  onLeaveProject: HomeViewProps['onLeaveProject'],
  project: ProjectSummary,
): (() => void) | undefined {
  return onLeaveProject === undefined
    ? undefined
    : () => {
        onLeaveProject(project);
      };
}

function favoriteHandler(
  onFavoriteChange: HomeViewProps['onFavoriteChange'],
  projectId: string,
): ((favorite: boolean) => void) | undefined {
  return onFavoriteChange === undefined
    ? undefined
    : (favorite) => {
        onFavoriteChange(projectId, favorite);
      };
}

/** An empty list says why it is empty and what to do (requirements §13.1). */
function EmptyProjects({ hasProjects, filter }: { hasProjects: boolean; filter: ProjectFilter }) {
  const [title, hint] = !hasProjects
    ? [
        'No projects yet',
        'Projects you create, and those you join by accepting an invitation, appear here.',
      ]
    : filter === 'favorites'
      ? ['No favorites here', 'Mark a project with its star to find it here quickly.']
      : ['No projects match', 'Try another filter, or clear the filter text.'];

  return (
    <div className={styles.empty} role="status">
      <p className={styles.emptyTitle}>{title}</p>
      <p className={styles.emptyHint}>{hint}</p>
    </div>
  );
}
