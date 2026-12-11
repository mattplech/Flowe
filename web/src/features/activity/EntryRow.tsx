// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import type { ReactNode } from 'react';
import {
  formatDateTime,
  formatTimeOfDay,
  useRegionalSettings,
  wallClockOf,
} from '../../shared/lib';
import { Avatar } from '../../shared/ui';
import styles from './Activity.module.css';
import type { ActivityEntry } from './api';
import { EntryText } from './EntryText';

/**
 * One entry: the actor's avatar, what they did, and when, in the user's clock (requirements §13.3).
 * Under a day's heading only the time is shown; in a task's history, the day too.
 */
export function EntryRow({
  entry,
  now,
  inTask = false,
  taskLink,
}: {
  entry: ActivityEntry;
  now: Date;
  inTask?: boolean;
  taskLink?: ((taskKey: string, children: ReactNode) => ReactNode) | undefined;
}) {
  const regional = useRegionalSettings();
  const time = wallClockOf(entry.occurredAt);
  return (
    <div className={clsx(styles.entry)}>
      <Avatar user={entry.actor.user ?? { id: 'system', displayName: 'System' }} />
      <div className={clsx(styles.entryBody)}>
        <p className={clsx(styles.sentence)}>
          <EntryText
            entry={entry}
            regional={regional}
            now={now}
            inTask={inTask}
            taskLink={taskLink}
          />
        </p>
        <time
          dateTime={entry.occurredAt}
          className={clsx(styles.time)}
          title={formatDateTime(entry.occurredAt, now, regional, { year: 'always' })}
        >
          {inTask
            ? formatDateTime(entry.occurredAt, now, regional)
            : formatTimeOfDay(time.hour, time.minute, regional.timeFormat)}
        </time>
      </div>
    </div>
  );
}
