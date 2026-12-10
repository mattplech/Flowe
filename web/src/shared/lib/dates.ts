// SPDX-License-Identifier: AGPL-3.0-or-later

import { parseDateTime, type CalendarDateTime } from '@internationalized/date';
import type { DateFormat, RegionalSettings, TimeFormat } from './regional';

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

const monthNames = [
  'Jan',
  'Feb',
  'Mar',
  'Apr',
  'May',
  'Jun',
  'Jul',
  'Aug',
  'Sep',
  'Oct',
  'Nov',
  'Dec',
];
const weekdayNames = ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];

/** A day on the user's clock, without its time. */
interface Day {
  year: number;
  month: number;
  day: number;
}

/**
 * A day in the user's date format (requirements §13.3): "Dec 8, 2026", "8 Dec 2026", "8. 12. 2026",
 * "12/8/2026" or "2026-12-08". `withYear: false` leaves the year out: "Dec 8", "8 Dec", "8. 12.",
 * "12/8", "12-08".
 */
export function formatDay(
  { year, month, day }: Day,
  format: DateFormat,
  withYear: boolean,
): string {
  const name = monthNames[month - 1] ?? '';
  const pad = (value: number) => String(value).padStart(2, '0');
  switch (format) {
    case 'monthNameDayYear':
      return withYear ? `${name} ${String(day)}, ${String(year)}` : `${name} ${String(day)}`;
    case 'dayMonthNameYear':
      return withYear ? `${String(day)} ${name} ${String(year)}` : `${String(day)} ${name}`;
    case 'dayMonthYearDotted':
      return withYear
        ? `${String(day)}. ${String(month)}. ${String(year)}`
        : `${String(day)}. ${String(month)}.`;
    case 'monthDayYearSlashed':
      return withYear
        ? `${String(month)}/${String(day)}/${String(year)}`
        : `${String(month)}/${String(day)}`;
    case 'iso':
      return withYear ? `${String(year)}-${pad(month)}-${pad(day)}` : `${pad(month)}-${pad(day)}`;
    default:
      return format satisfies never;
  }
}

/** A time of day on the user's clock: "14:30", or "2:30 PM" on the 12-hour clock. */
export function formatTimeOfDay(hour: number, minute: number, format: TimeFormat): string {
  const minutes = String(minute).padStart(2, '0');
  if (format === 'twentyFourHour') {
    return `${String(hour).padStart(2, '0')}:${minutes}`;
  }
  return `${String(hour % 12 === 0 ? 12 : hour % 12)}:${minutes} ${hour < 12 ? 'AM' : 'PM'}`;
}

/** The year on the user's clock at the moment `now`. */
function currentYear(now: Date, timeZone: string): number {
  return Number(new Intl.DateTimeFormat('en', { timeZone, year: 'numeric' }).format(now));
}

/**
 * A timestamp on the user's clock, in their date and time format, with the year only when it isn't
 * the current year: "Dec 5, 14:30", "Dec 5, 2027, 14:30".
 */
export function formatDateTime(
  timestamp: string,
  now: Date,
  settings: RegionalSettings,
  options: { year?: 'always' } = {},
): string {
  const time = wallClockOf(timestamp);
  const withYear = options.year === 'always' || time.year !== currentYear(now, settings.timeZone);
  return `${formatDay(time, settings.dateFormat, withYear)}, ${formatTimeOfDay(time.hour, time.minute, settings.timeFormat)}`;
}

/** A timestamp's day on the user's clock, in their date format, always with the year, as the admin area lists dates. */
export function formatDate(timestamp: string, settings: RegionalSettings): string {
  return formatDay(wallClockOf(timestamp), settings.dateFormat, true);
}

/** The example the Regional settings show: "Tue, Dec 8, 2026, 14:30". */
export function formatExample(
  day: Day & { hour: number; minute: number },
  settings: RegionalSettings,
): string {
  const weekday =
    weekdayNames[(new Date(Date.UTC(day.year, day.month - 1, day.day)).getUTCDay() + 6) % 7] ?? '';
  return `${weekday}, ${formatDay(day, settings.dateFormat, true)}, ${formatTimeOfDay(day.hour, day.minute, settings.timeFormat)}`;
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
