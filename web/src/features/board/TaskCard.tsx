// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import { timeAgo, usePendingItems } from '../../shared/lib';
import {
  AvatarStack,
  CircleCheckIcon,
  DueDate,
  GripIcon,
  PriorityIcon,
  TagList,
} from '../../shared/ui';
import type { BoardTask } from './api';
import { useCardDrag } from './dnd/DragAndDrop';
import { lastDragEndedAt } from './dnd/dragController';
import { useDragState } from './dnd/dragStore';
import { useBoardMembers } from './members';
import { useBoardTags } from './tags';
import styles from './TaskCard.module.css';

/**
 * A task on the board (requirements §8.3). The whole card starts a drag: with a mouse once the
 * pointer has moved a little, on touch after a long press, and with Space from the keyboard
 * (ADR 0039). Clicking or tapping it without dragging, or Enter while it has focus, opens the task.
 * Without UpdateTask it only opens.
 */
export function TaskCard({
  task,
  isInDoneColumn,
  now,
  canMove,
  isHighlighted = false,
  onOpen,
}: {
  task: BoardTask;
  isInDoneColumn: boolean;
  now: Date;
  canMove: boolean;
  /** Just landed where the user may not have looked, e.g. with reduced motion (requirements §8.5). */
  isHighlighted?: boolean;
  onOpen: (task: BoardTask) => void;
}) {
  return (
    <DraggableCard
      task={task}
      canMove={canMove}
      className={clsx(
        styles.card,
        isInDoneColumn && styles.done,
        canMove && styles.movable,
        isHighlighted && styles.highlighted,
      )}
      onOpen={onOpen}
    >
      <TaskCardContent task={task} isInDoneColumn={isInDoneColumn} now={now} />
    </DraggableCard>
  );
}

/**
 * The part of a card that reads dnd-kit's state. Every draggable re-renders whenever dnd-kit's
 * context changes during a drag; keeping its hook in this thin shell means only the shell
 * re-renders then, while the card's content, passed in as an element, is reused unchanged.
 */
function DraggableCard({
  task,
  canMove,
  className,
  onOpen,
  children,
}: {
  task: BoardTask;
  canMove: boolean;
  className: string;
  onOpen: (task: BoardTask) => void;
  children: ReactNode;
}) {
  const { setNode, props: dragProps } = useCardDrag(task.id, !canMove);
  return (
    <div
      ref={setNode}
      {...dragProps}
      role="button"
      tabIndex={0}
      aria-label={`${task.key}: ${task.title}`}
      data-card-id={task.id}
      className={className}
      onClick={() => {
        // A mouse drag ends with a click on whatever is under the pointer; that click opens nothing.
        if (useDragState.getState().drag === null && performance.now() - lastDragEndedAt() > 300) {
          onOpen(task);
        }
      }}
      onKeyDown={(event) => {
        if (event.key === 'Enter' && useDragState.getState().drag === null) {
          event.preventDefault();
          onOpen(task);
          return;
        }
        dragProps.onKeyDown?.(event);
      }}
    >
      {children}
    </div>
  );
}

/**
 * The card's content, shared by the board and the dragged card. The top part holds information
 * only: the priority, the task key and when the task last changed, or was completed in the done
 * column. The body shows the title, a preview of the description, the tags in one line, the due
 * date and the assignees' avatars; cards in the done column are compact, without the preview and
 * the due date. The checklist and attachment counts join the card with their steps. A tag or an
 * assignee whose removal waits for its "Undo" popup to run out is left out meanwhile (ADR 0041).
 */
export function TaskCardContent({
  task,
  isInDoneColumn,
  now,
}: {
  task: BoardTask;
  isInDoneColumn: boolean;
  now: Date;
}) {
  const completedAt = isInDoneColumn ? task.completedAt : null;
  const members = useBoardMembers();
  const boardTags = useBoardTags();
  const pending = usePendingItems(task.id);
  const tags = task.tags
    .filter((id) => !pending.has(id))
    .map((id) => boardTags.get(id))
    .filter((tag) => tag !== undefined);
  const assignees = task.assignees
    .filter((id) => !pending.has(id))
    .map((id) => members.get(id))
    .filter((member) => member !== undefined);
  const showsDueDate = !isInDoneColumn && task.dueAt != null;
  return (
    <>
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
        {tags.length > 0 && <TagList tags={tags} />}
        {(showsDueDate || assignees.length > 0) && (
          <div className={clsx(styles.footer)}>
            {showsDueDate && task.dueAt != null && (
              <DueDate dueAt={task.dueAt} now={now} isCompleted={false} />
            )}
            {assignees.length > 0 && (
              <span
                className={clsx(styles.assignees)}
                title={`Assigned to ${assignees.map((assignee) => assignee.displayName).join(', ')}`}
              >
                <AvatarStack users={assignees} max={3} />
              </span>
            )}
          </div>
        )}
      </div>
    </>
  );
}

/** The card being dragged, drawn in the overlay that swings (requirements §8.5). */
export function DraggedTaskCard({
  task,
  isInDoneColumn,
  now,
}: {
  task: BoardTask;
  isInDoneColumn: boolean;
  now: Date;
}) {
  return (
    <div className={clsx(styles.card, isInDoneColumn && styles.done, styles.dragging)}>
      <TaskCardContent task={task} isInDoneColumn={isInDoneColumn} now={now} />
    </div>
  );
}
