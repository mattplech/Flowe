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
import { count, editedAgo } from './text';

/**
 * A project on the home page (requirements §13.8): its identity, owner and number of tasks, its
 * tags, when it was last edited and who is viewing it. The card opens the project's board; the
 * star marks it as a favorite. Favorites and the project options menu arrive with later steps, so
 * their buttons are disabled until then.
 */
export function ProjectCard({
  project,
  userId,
  now,
  onFavoriteChange,
}: {
  project: ProjectSummary;
  userId: string;
  now: Date;
  /** Without it, the star is disabled. */
  onFavoriteChange?: ((favorite: boolean) => void) | undefined;
}) {
  const owner = project.owner.id === userId ? 'You' : project.owner.displayName;
  const viewers = project.viewers;

  return (
    <article className={styles.card}>
      <ProjectIdentity
        name={project.name}
        color={project.color}
        href={`/p/${project.key}`}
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
            <IconButton aria-label={`Options for ${project.name}`} isDisabled>
              <MoreIcon size={18} />
            </IconButton>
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
