// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { formatDateTime, type RegionalSettings } from '../../shared/lib';
import {
  MarkdownPreview,
  PriorityIcon,
  priorityLabels,
  type ConflictChange,
} from '../../shared/ui';
import type { TaskDetail } from './api';
import styles from './TaskDialog.module.css';

/**
 * The task's fields that someone else changed since the user loaded it (requirements §9.1), with
 * their values now: the fields conflict detection covers, which aren't lists.
 */
export function taskConflictChanges(
  loaded: TaskDetail,
  current: TaskDetail,
  now: Date,
  regional: RegionalSettings,
): ConflictChange[] {
  const changes: ConflictChange[] = [];
  if (current.title !== loaded.title) {
    changes.push({ label: 'Title', value: <bdi>{current.title}</bdi> });
  }
  if (current.description !== loaded.description) {
    changes.push(
      current.description === ''
        ? { label: 'Description', value: 'None' }
        : {
            label: 'Description',
            value: 'Show',
            details: <MarkdownPreview markdown={current.description} />,
          },
    );
  }
  if (current.priority !== loaded.priority) {
    changes.push({
      label: 'Priority',
      value: (
        <span className={clsx(styles.priority)}>
          <PriorityIcon priority={current.priority} />
          {priorityLabels[current.priority]}
        </span>
      ),
    });
  }
  if (instantOf(current.dueAt) !== instantOf(loaded.dueAt)) {
    changes.push({
      label: 'Due date',
      value: current.dueAt == null ? 'None' : formatDateTime(current.dueAt, now, regional),
    });
  }
  return changes;
}

/** A timestamp as a number, so the same moment written with another offset compares equal. */
function instantOf(timestamp: string | null | undefined): number | undefined {
  return timestamp == null ? undefined : Date.parse(timestamp);
}
