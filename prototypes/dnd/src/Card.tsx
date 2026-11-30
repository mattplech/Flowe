// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import {
  Calendar,
  CircleAlert,
  CircleCheck,
  Clock,
  GripVertical,
  ListChecks,
  Paperclip,
  type LucideIcon,
} from 'lucide-react';
import type { KeyboardEvent, ReactNode } from 'react';
import { AvatarStack } from '../../../web/src/shared/ui/Avatar.tsx';
import { TagList } from '../../../web/src/shared/ui/TagList.tsx';
import { useBoard } from './boardStore.ts';
import type { Due, Priority, Task } from './data.ts';
import { lastDragEndedAt } from './dragController.ts';
import { useUi } from './dragStore.ts';
import { adapter, config } from './settings.ts';

// The task card of the design (Figma "Task card"): a handle strip with grip, priority, task key
// and edited time, then the title, the description preview, tags, and a footer with the due
// date, checklist progress, attachment count and assignees.

const priorityNames: Record<Priority, string> = {
  low: 'Low',
  normal: 'Normal',
  high: 'High',
  critical: 'Critical',
};
const filledBars: Record<Priority, number> = { low: 1, normal: 2, high: 3, critical: 0 };

/** Signal bars for Low, Normal and High; a badge with an exclamation mark for Critical. */
function PriorityIcon({ priority }: { priority: Priority }) {
  const name = `${priorityNames[priority]} priority`;
  return (
    <span
      className={clsx('priority', `priority-${priority}`)}
      role="img"
      aria-label={name}
      title={name}
    >
      {priority === 'critical' ? (
        <span className="priority-badge" />
      ) : (
        [0, 1, 2].map((bar) => (
          <span
            key={bar}
            className={clsx('priority-bar', bar < filledBars[priority] && 'priority-bar-filled')}
          />
        ))
      )}
    </span>
  );
}

const dueIcons: Record<Due['state'], LucideIcon> = {
  overdue: CircleAlert,
  soon: Clock,
  later: Calendar,
};

function DueDate({ due }: { due: Due }) {
  const Icon = dueIcons[due.state];
  return (
    <span className={clsx('due', `due-${due.state}`)}>
      <Icon size={14} aria-hidden />
      {due.label}
    </span>
  );
}

/** The card's handle strip, shared by the board and the drag overlay. In a done column it shows
 * when the task was completed instead of when it was last edited (§8.3). */
export function CardHandle({ task, done }: { task: Task; done: boolean }) {
  return (
    <>
      <span className="card-key">
        <GripVertical className="card-grip" size={14} aria-hidden />
        <PriorityIcon priority={task.priority} />
        {task.key}
      </span>
      {done ? (
        <span className="card-stamp card-stamp-done">
          <CircleCheck size={12} aria-hidden />
          {task.completed}
        </span>
      ) : (
        <span className="card-stamp">{task.edited}</span>
      )}
    </>
  );
}

function Counts({ task }: { task: Task }) {
  if (task.checklist === null && task.attachments === 0) return null;
  return (
    <span className="card-counts">
      {task.checklist && (
        <span className="card-count" title="Checklist">
          <ListChecks size={14} aria-hidden />
          {task.checklist.done}/{task.checklist.total}
        </span>
      )}
      {task.attachments > 0 && (
        <span className="card-count" title="Attachments">
          <Paperclip size={14} aria-hidden />
          {task.attachments}
        </span>
      )}
    </span>
  );
}

/** The body. Cards in done columns are compact: the title, then tags, counts and assignees in
 * one row, without the description preview and the due date (§8.3). */
export function CardBody({ task, done }: { task: Task; done: boolean }) {
  const hasCounts = task.checklist !== null || task.attachments > 0;
  if (done) {
    return (
      <div className="card-body">
        <p className="card-title card-title-done">{task.title}</p>
        {(task.tags.length > 0 || hasCounts || task.assignees.length > 0) && (
          <div className="card-footer card-footer-done">
            <div className="card-done-tags">
              {task.tags.length > 0 && <TagList tags={task.tags} />}
            </div>
            <Counts task={task} />
            {task.assignees.length > 0 && <AvatarStack users={task.assignees} />}
          </div>
        )}
      </div>
    );
  }
  const hasFooter = task.due !== null || hasCounts || task.assignees.length > 0;
  return (
    <div className="card-body">
      <p className="card-title">{task.title}</p>
      {task.preview && <p className="card-preview">{task.preview}</p>}
      {task.tags.length > 0 && <TagList tags={task.tags} />}
      {hasFooter && (
        <div className="card-footer">
          <div className="card-meta">
            {task.due && <DueDate due={task.due} />}
            <Counts task={task} />
          </div>
          {task.assignees.length > 0 && <AvatarStack users={task.assignees} />}
        </div>
      )}
    </div>
  );
}

/**
 * The parts of a card that read the drag-and-drop library's state. With @dnd-kit/core, every
 * draggable re-renders whenever a drag starts or ends anywhere on the board; keeping the library's
 * hook in this thin shell means only the shell re-renders then. The card's content is passed in as
 * elements, which React reuses unchanged.
 */
function DraggableShell({
  taskId,
  taskKey,
  label,
  className,
  handle,
  children,
}: {
  taskId: string;
  taskKey: string;
  label: string;
  className: string;
  handle: ReactNode;
  children: ReactNode;
}) {
  const { rootRef, rootProps, handleRef, handleProps } = adapter.useCardDrag(taskId);
  // §8.3 lets only the top part start a drag; grab=card tries the whole card instead.
  const wholeCard = config.grab === 'card';
  const open = () => {
    useUi.setState({ openedTaskKey: taskKey });
  };
  // A mouse drag ends with a click on whatever is under the pointer; that click opens nothing.
  const onClick = () => {
    if (!useUi.getState().drag && performance.now() - lastDragEndedAt() > 300) open();
  };
  const onKeyDown = (event: KeyboardEvent<HTMLElement>) => {
    if (event.key === 'Enter' && !useUi.getState().drag) {
      event.preventDefault();
      open();
      return;
    }
    rootProps.onKeyDown?.(event);
  };
  return (
    <div
      ref={rootRef}
      {...rootProps}
      {...(wholeCard ? handleProps : {})}
      data-grab={wholeCard ? 'card' : undefined}
      className={className}
      data-card-id={taskId}
      aria-label={label}
      onKeyDown={onKeyDown}
      onClick={onClick}
    >
      <div ref={handleRef} {...(wholeCard ? {} : handleProps)} className="card-handle">
        {handle}
      </div>
      {children}
    </div>
  );
}

export function Card({ taskId, done }: { taskId: string; done: boolean }) {
  const task = useBoard((state) => state.tasks[taskId]);
  const highlighted = useUi((state) => state.highlightedTaskId === taskId);
  if (!task) return null;
  return (
    <DraggableShell
      taskId={taskId}
      taskKey={task.key}
      label={`${task.key} ${task.title}`}
      className={clsx('card', highlighted && 'card-highlighted')}
      handle={<CardHandle task={task} done={done} />}
    >
      <CardBody task={task} done={done} />
    </DraggableShell>
  );
}
