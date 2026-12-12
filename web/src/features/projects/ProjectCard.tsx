// SPDX-License-Identifier: AGPL-3.0-or-later

import { usePendingItems } from '../../shared/lib';
import { AvatarStack, IconToggleButton, StarIcon, TagList, VisuallyHidden } from '../../shared/ui';
import { canOpenSettings } from './api';
import styles from './cards.module.css';
import type { ProjectSummary } from './model';
import { ProjectIdentity } from './ProjectIdentity';
import { ProjectOptionsMenu } from './ProjectOptionsMenu';
import { count, editedAgo } from './text';

/**
 * A project on the home page (requirements §13.8): its identity, owner and number of tasks, its
 * project tags, when it was last edited and who is viewing it. A project tag whose deletion waits
 * for its "Undo" popup is left out meanwhile (requirements §7.1). The card opens the project's board; the
 * star marks it as a favorite, and the options button opens the project's options menu: Project
 * details, Project settings and Leave project, each for those who may use it.
 */
export function ProjectCard({
  project,
  userId,
  now,
  onFavoriteChange,
  onOpen,
  onLeave,
}: {
  project: ProjectSummary;
  userId: string;
  now: Date;
  /** Without it, the star is disabled. */
  onFavoriteChange?: ((favorite: boolean) => void) | undefined;
  /** Opens Project details or the project settings (requirements §7.1), or the board's activity log (requirements §10.1). */
  onOpen?: ((dialog: 'details' | 'settings' | 'activity') => void) | undefined;
  /** "Leave project", offered unless the user owns the project (requirements §7.4). */
  onLeave?: (() => void) | undefined;
}) {
  const isOwner = project.owner.id === userId;
  const pendingTags = usePendingItems(project.id);
  const options = (
    <ProjectOptionsMenu
      projectName={project.name}
      onDetails={
        onOpen === undefined
          ? undefined
          : () => {
              onOpen('details');
            }
      }
      onActivity={
        onOpen === undefined || !project.permissions.includes('viewActivityLog')
          ? undefined
          : () => {
              onOpen('activity');
            }
      }
      onSettings={
        onOpen === undefined || !canOpenSettings(project.permissions)
          ? undefined
          : () => {
              onOpen('settings');
            }
      }
      onLeave={isOwner ? undefined : onLeave}
    />
  );
  const owner = isOwner ? 'You' : project.owner.displayName;
  const viewers = project.viewers;

  return (
    <article className={styles.card}>
      <ProjectIdentity
        name={project.name}
        color={project.color}
        projectKey={project.key}
        meta={
          <>
            <bdi>{owner}</bdi> · {count(project.taskCount, 'task')}
          </>
        }
        actions={
          <>
            <IconToggleButton
              aria-label={`Favorite ${project.name}`}
              isSelected={project.favorite}
              isDisabled={onFavoriteChange === undefined}
              {...(onFavoriteChange === undefined ? {} : { onChange: onFavoriteChange })}
              className={styles.favorite}
            >
              <StarIcon size={18} fill={project.favorite ? 'currentColor' : 'none'} />
            </IconToggleButton>
            {options}
          </>
        }
      />
      <TagList tags={project.tags.filter((tag) => !pendingTags.has(tag.id))} />
      <div className={styles.footer}>
        <span className={styles.edited}>{editedAgo(project.lastEditedAt, now)}</span>
        {viewers.length > 0 && (
          <span className={styles.presence} title={viewers.map((v) => v.displayName).join(', ')}>
            <AvatarStack users={viewers} />
            <span className={styles.online}>
              <span className={styles.dot} />
              {viewers.length} online
              <VisuallyHidden>
                {`: ${viewers.map((viewer) => viewer.displayName).join(', ')}`}
              </VisuallyHidden>
            </span>
          </span>
        )}
      </div>
    </article>
  );
}
