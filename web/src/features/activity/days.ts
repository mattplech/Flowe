// SPDX-License-Identifier: AGPL-3.0-or-later

import { CalendarDate, today } from '@internationalized/date';
import { formatDay, wallClockOf, type RegionalSettings } from '../../shared/lib';
import type { ActivityEntry } from './api';

const weekdayNames = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];

/** The day of an entry on the user's calendar; the server writes times in the user's time zone. */
export function dayOf(entry: ActivityEntry): CalendarDate {
  const time = wallClockOf(entry.occurredAt);
  return new CalendarDate(time.year, time.month, time.day);
}

/**
 * The heading of a day in the log (requirements §10.1): "Today", "Yesterday", or the weekday and
 * the day in the user's date format, "Mon, Dec 7", with the year when it isn't the current one.
 */
export function dayHeading(day: CalendarDate, regional: RegionalSettings): string {
  const current = today(regional.timeZone);
  if (day.compare(current) === 0) {
    return 'Today';
  }
  if (day.compare(current.subtract({ days: 1 })) === 0) {
    return 'Yesterday';
  }
  const weekday =
    weekdayNames[(new Date(Date.UTC(day.year, day.month - 1, day.day)).getUTCDay() + 6) % 7] ?? '';
  return `${weekday}, ${formatDay(day, regional.dateFormat, day.year !== current.year)}`;
}

/** A row of the log's list: a day's heading, or an entry. */
export type LogRow =
  | { kind: 'day'; key: string; heading: string }
  | { kind: 'entry'; key: string; entry: ActivityEntry };

/** The entries, newest first, with a heading before the first entry of each day. */
export function rowsOf(entries: readonly ActivityEntry[], regional: RegionalSettings): LogRow[] {
  const rows: LogRow[] = [];
  let previous: CalendarDate | undefined;
  for (const entry of entries) {
    const day = dayOf(entry);
    if (previous === undefined || day.compare(previous) !== 0) {
      rows.push({ kind: 'day', key: `day-${day.toString()}`, heading: dayHeading(day, regional) });
      previous = day;
    }
    rows.push({ kind: 'entry', key: entry.id, entry });
  }
  return rows;
}
