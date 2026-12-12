// SPDX-License-Identifier: AGPL-3.0-or-later

import { CalendarDate, today } from '@internationalized/date';
import { formatDay, type RegionalSettings } from '../../shared/lib';
import type { ActivityGroup, ActivityQuery } from './api';

/** The date range filter (requirements §10.1): a preset, or two days, both included. */
export type DateRange =
  | { kind: 'any' }
  | { kind: 'today' }
  | { kind: 'last7' }
  | { kind: 'last30' }
  | { kind: 'custom'; from: CalendarDate; to: CalendarDate };

export type PresetRange = Exclude<DateRange, { kind: 'custom' }>['kind'];

export interface ActivityFilters {
  /** The member whose changes are listed; none for everyone's. */
  userId?: string | undefined;
  group?: ActivityGroup | undefined;
  range: DateRange;
}

export const noFilters: ActivityFilters = { range: { kind: 'any' } };

export const groupLabels: Record<ActivityGroup, string> = {
  tasks: 'Tasks',
  columns: 'Columns',
  members: 'Members and invitations',
  project: 'Project',
  tags: 'Tags',
  trash: 'Trash',
};

export const presetLabels: Record<PresetRange, string> = {
  any: 'Any time',
  today: 'Today',
  last7: 'Last 7 days',
  last30: 'Last 30 days',
};

export function hasFilters(filters: ActivityFilters): boolean {
  return (
    filters.userId !== undefined || filters.group !== undefined || filters.range.kind !== 'any'
  );
}

/** The days a range covers on the user's calendar today: "Last 7 days" are today and the six before it. */
export function daysOf(
  range: DateRange,
  timeZone: string,
): { from: CalendarDate; to: CalendarDate } | undefined {
  const current = today(timeZone);
  switch (range.kind) {
    case 'any':
      return undefined;
    case 'today':
      return { from: current, to: current };
    case 'last7':
      return { from: current.subtract({ days: 6 }), to: current };
    case 'last30':
      return { from: current.subtract({ days: 29 }), to: current };
    case 'custom':
      return { from: range.from, to: range.to };
    default:
      return range satisfies never;
  }
}

/** The request's filters; the server reads the days in the user's time zone. */
export function queryOf(filters: ActivityFilters, timeZone: string): ActivityQuery {
  const days = daysOf(filters.range, timeZone);
  return {
    user: filters.userId,
    group: filters.group,
    from: days?.from.toString(),
    to: days?.to.toString(),
  };
}

/** How the range filter shows its value: a preset's name, or "Dec 1 – Dec 11". */
export function rangeLabel(range: DateRange, regional: RegionalSettings): string {
  if (range.kind !== 'custom') {
    return presetLabels[range.kind];
  }
  const thisYear = today(regional.timeZone).year;
  const withYear = range.from.year !== thisYear || range.to.year !== thisYear;
  const from = formatDay(range.from, regional.dateFormat, withYear);
  return range.from.compare(range.to) === 0
    ? from
    : `${from} – ${formatDay(range.to, regional.dateFormat, withYear)}`;
}

/** The line beside the Filters button on phones: "All members · All actions · Any time". */
export function filtersSummary(
  filters: ActivityFilters,
  memberName: string | undefined,
  regional: RegionalSettings,
): string {
  return [
    memberName ?? 'All members',
    filters.group === undefined ? 'All actions' : groupLabels[filters.group],
    rangeLabel(filters.range, regional),
  ].join(' · ');
}

const groupObjects: Record<ActivityGroup, string> = {
  tasks: 'any tasks',
  columns: 'any columns',
  members: 'any members or invitations',
  project: 'the project’s name, description, color or owner',
  tags: 'any tags',
  trash: 'anything in the trash',
};

/**
 * Why the filtered log is empty, as the design words it: "Tomás Silva hasn't changed anything in
 * this project in the last 7 days."
 */
export function emptyExplanation(
  filters: ActivityFilters,
  memberName: string | undefined,
  regional: RegionalSettings,
): string {
  const who = memberName === undefined ? 'Nobody has' : `${memberName} hasn’t`;
  const what = filters.group === undefined ? 'anything' : groupObjects[filters.group];
  const when = whenOf(filters.range, regional);
  return `${who} changed ${what} in this project${when}.`;
}

function whenOf(range: DateRange, regional: RegionalSettings): string {
  switch (range.kind) {
    case 'any':
      return '';
    case 'today':
      return ' today';
    case 'last7':
      return ' in the last 7 days';
    case 'last30':
      return ' in the last 30 days';
    case 'custom':
      return range.from.compare(range.to) === 0
        ? ` on ${rangeLabel(range, regional)}`
        : ` between ${rangeLabel({ ...range, to: range.from }, regional)} and ${rangeLabel({ ...range, from: range.to }, regional)}`;
    default:
      return range satisfies never;
  }
}
