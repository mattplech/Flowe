// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { dueStateOf, formatDateTime, timeUntilDue, useRegionalSettings } from '../lib';
import styles from './DueDate.module.css';
import { AlertIcon, CalendarIcon, ClockIcon } from './icons';
import { VisuallyHidden } from './VisuallyHidden';

const descriptions = { later: 'Due', soon: 'Due soon', overdue: 'Overdue' } as const;

/**
 * A due date as a chip (requirements §8.3): "Dec 5, 12:00" on the user's clock, tinted amber when
 * it is due within 24 hours and rose when it is overdue, with an icon and a label for screen
 * readers, so color is never the only signal. Tasks in the done column are never highlighted.
 * Resting the pointer on it shows how long is left: "Due in 3 days" or "Overdue by 2 hours".
 */
export function DueDate({
  dueAt,
  now,
  isCompleted,
  className,
}: {
  dueAt: string;
  now: Date;
  isCompleted: boolean;
  className?: string | undefined;
}) {
  const regional = useRegionalSettings();
  const state = dueStateOf(dueAt, now, isCompleted);
  const Icon = state === 'overdue' ? AlertIcon : state === 'soon' ? ClockIcon : CalendarIcon;
  const text = formatDateTime(dueAt, now, regional);
  return (
    <span
      className={clsx(styles.chip, styles[state], className)}
      title={timeUntilDue(dueAt, now, isCompleted)}
    >
      <Icon size={14} aria-hidden />
      <VisuallyHidden>{descriptions[state]}: </VisuallyHidden>
      <time dateTime={dueAt}>{text}</time>
    </span>
  );
}
