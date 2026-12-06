// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { timeAgo } from '../../shared/lib';
import { CircleCheckIcon, DueDate, GripIcon, PriorityIcon } from '../../shared/ui';
import type { BoardTask } from './api';
import styles from './TaskCard.module.css';

/**
 * A task on the board (requirements §8.3). The top part holds information only: the priority, the
 * task key and when the task last changed, or was completed in the done column. The body shows the
 * title, a preview of the description and the due date; cards in the done column are compact.
 * Clicking or tapping anywhere on the card, or Enter while it has focus, opens the task. Tags,
 * assignees and the checklist and attachment counts join the card with their steps; dragging
 * arrives with the next part of the step.
 */
export function TaskCard({
  task,
  isInDoneColumn,
  now,
  onOpen,
}: {
  task: BoardTask;
  isInDoneColumn: boolean;
  now: Date;
  onOpen: (task: BoardTask) => void;
}) {
  const completedAt = isInDoneColumn ? task.completedAt : null;
  return (
    <div
      role="button"
      tabIndex={0}
      aria-label={`${task.key}: ${task.title}`}
      className={clsx(styles.card, isInDoneColumn && styles.done)}
      onClick={() => {
        onOpen(task);
      }}
      onKeyDown={(event) => {
        if (event.key === 'Enter') {
          event.preventDefault();
          onOpen(task);
        }
      }}
    >
      <div className={clsx(styles.top)}>
        <span className={clsx(styles.identity)}>
          <GripIcon size={14} className={styles.grip} aria-hidden />
          <PriorityIcon priority={task.priority} />
          <span className={clsx(styles.key)}>{task.key}</span>
        </span>
        {completedAt != null ? (
          <span className={clsx(styles.stamp, styles.completed)}>
            <CircleCheckIcon size={12} aria-hidden />
            Completed {timeAgo(completedAt, now)}
          </span>
        ) : (
          <span className={clsx(styles.stamp)}>Edited {timeAgo(task.updatedAt, now)}</span>
        )}
      </div>
      <div className={clsx(styles.body)}>
        <p className={clsx(styles.title)}>
          <bdi>{task.title}</bdi>
        </p>
        {!isInDoneColumn && task.descriptionPreview !== '' && (
          <p className={clsx(styles.preview)}>{task.descriptionPreview}</p>
        )}
        {!isInDoneColumn && task.dueAt != null && (
          <div className={clsx(styles.footer)}>
            <DueDate dueAt={task.dueAt} now={now} isCompleted={false} />
          </div>
        )}
      </div>
    </div>
  );
}
