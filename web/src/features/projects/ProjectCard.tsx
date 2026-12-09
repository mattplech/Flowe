// SPDX-License-Identifier: AGPL-3.0-or-later

import {
  AvatarStack,
  IconButton,
  IconToggleButton,
  MoreIcon,
  StarIcon,
  TagList,
  VisuallyHidden,
} from '../../shared/ui';
import styles from './cards.module.css';
import type { ProjectSummary } from './model';
import { ProjectIdentity } from './ProjectIdentity';
import { ProjectOptionsMenu } from './ProjectOptionsMenu';
import { count, editedAgo } from './text';

/**
 * A project on the home page (requirements §13.8): its identity, owner and number of tasks, its
 * tags, when it was last edited and who is viewing it. The card opens the project's board; the
 * star marks it as a favorite, and the options button opens the project's options menu. Favorites
 * arrive with a later step, so the star is disabled until then; so is the options button of the
 * user's own projects, whose menu has no item before Project details arrive.
 */
export function ProjectCard({
  project,
  userId,
  now,
  onFavoriteChange,
  onLeave,
}: {
  project: ProjectSummary;
  userId: string;
  now: Date;
  /** Without it, the star is disabled. */
  onFavoriteChange?: ((favorite: boolean) => void) | undefined;
  /** "Leave project", offered unless the user owns the project (requirements §7.4). */
  onLeave?: (() => void) | undefined;
}) {
  const isOwner = project.owner.id === userId;
  const options = (
    <ProjectOptionsMenu projectName={project.name} onLeave={isOwner ? undefined : onLeave} />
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
            {/* With no item for the user yet, the button stays, disabled, until Project details join the menu. */}
            {!isOwner && onLeave !== undefined ? (
              options
            ) : (
              <IconButton aria-label={`Options for ${project.name}`} isDisabled>
                <MoreIcon size={18} />
              </IconButton>
            )}
          </>
        }
      />
      <TagList tags={project.tags} />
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
