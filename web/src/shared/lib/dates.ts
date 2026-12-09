// SPDX-License-Identifier: AGPL-3.0-or-later

import { parseDateTime, type CalendarDateTime } from '@internationalized/date';

/**
 * The time on the user's clock that an API timestamp shows. The server writes timestamps in the
 * user's stored time zone, with its offset (ADR 0021), so the part before the offset is that
 * clock, whatever zone the browser is in.
 */
export function wallClockOf(timestamp: string): CalendarDateTime {
  return parseDateTime(timestamp.slice(0, 19));
}

/** A time on the user's clock for a request: without an offset, the server reads it in the user's zone. */
export function timestampOf(time: CalendarDateTime): string {
  return time.toString();
}

const withinYear = new Intl.DateTimeFormat('en', {
  month: 'short',
  day: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
  timeZone: 'UTC',
});

const withYear = new Intl.DateTimeFormat('en', {
  year: 'numeric',
  month: 'short',
  day: 'numeric',
  hour: '2-digit',
  minute: '2-digit',
  hourCycle: 'h23',
  timeZone: 'UTC',
});

/**
 * "Dec 5, 12:00" on the user's clock, with the year when it isn't this year: "Dec 5, 2027, 12:00".
 * The 24-hour clock is the design's; the user's own preference arrives with the regional settings.
 */
export function formatDateTime(
  timestamp: string,
  now: Date,
  options: { year?: 'always' } = {},
): string {
  const time = wallClockOf(timestamp);
  const instant = new Date(Date.UTC(time.year, time.month - 1, time.day, time.hour, time.minute));
  return (
    options.year === 'always' || time.year !== now.getFullYear() ? withYear : withinYear
  ).format(instant);
}

const dateOnly = new Intl.DateTimeFormat('en', {
  year: 'numeric',
  month: 'short',
  day: 'numeric',
  timeZone: 'UTC',
});

/** "Dec 7, 2026": the day on the user's clock, always with the year, as the admin area lists dates. */
export function formatDate(timestamp: string): string {
  const time = wallClockOf(timestamp);
  return dateOnly.format(new Date(Date.UTC(time.year, time.month - 1, time.day)));
}

/** How a due date is highlighted (requirements §8.3): due within 24 hours, or overdue. */
export type DueState = 'later' | 'soon' | 'overdue';

const day = 24 * 60 * 60 * 1000;

/** Tasks in the done column are never overdue or due soon (requirements §14.4). */
export function dueStateOf(dueAt: string, now: Date, isCompleted: boolean): DueState {
  if (isCompleted) {
    return 'later';
  }
  const left = new Date(dueAt).getTime() - now.getTime();
  return left < 0 ? 'overdue' : left <= day ? 'soon' : 'later';
}

const durationUnits = [
  { unit: 'year', ms: 365 * day },
  { unit: 'month', ms: 30 * day },
  { unit: 'day', ms: day },
  { unit: 'hour', ms: 60 * 60 * 1000 },
  { unit: 'minute', ms: 60 * 1000 },
] as const;

/** "3 days", "1 hour": a length of time in its largest whole unit, rounded down. */
function formatDuration(ms: number): string {
  for (const { unit, ms: length } of durationUnits) {
    const count = Math.floor(ms / length);
    if (count >= 1) {
      return `${String(count)} ${unit}${count === 1 ? '' : 's'}`;
    }
  }
  return 'less than a minute';
}

/**
 * How long until a due date, shown when the pointer rests on it: "Due in 3 days", "Overdue by
 * 2 hours", or for a task in the done column, which is never overdue, "Was due 2 hours ago".
 */
export function timeUntilDue(dueAt: string, now: Date, isCompleted: boolean): string {
  const left = new Date(dueAt).getTime() - now.getTime();
  if (left >= 0) {
    return `Due in ${formatDuration(left)}`;
  }
  return isCompleted
    ? `Was due ${formatDuration(-left)} ago`
    : `Overdue by ${formatDuration(-left)}`;
}
