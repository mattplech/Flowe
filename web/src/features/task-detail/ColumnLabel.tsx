// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { accentClass, CircleCheckIcon, type AccentName } from '../../shared/ui';
import styles from './TaskDialog.module.css';

/** The column a task is in, with its color dot, or the done column's check (requirements §8.2). */
export interface TaskColumn {
  id: string;
  name: string;
  color: AccentName;
  isDone: boolean;
}

export function ColumnLabel({ column }: { column: TaskColumn | undefined }) {
  if (column === undefined) {
    return null;
  }
  return (
    <span className={clsx(styles.column)}>
      {column.isDone ? (
        <CircleCheckIcon size={14} className={styles.doneIcon} aria-hidden />
      ) : (
        <span className={clsx(styles.dot, accentClass(column.color))} aria-hidden />
      )}
      <bdi>{column.name}</bdi>
    </span>
  );
}
