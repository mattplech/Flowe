// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import {
  formatDate,
  formatDateTime,
  formatDay,
  formatExample,
  formatTimeOfDay,
  timeUntilDue,
} from './dates';

const now = new Date('2026-12-06T12:00:00Z');

describe('timeUntilDue', () => {
  it.each([
    ['2026-12-06T12:00:30+00:00', 'Due in less than a minute'],
    ['2026-12-06T12:01:00+00:00', 'Due in 1 minute'],
    ['2026-12-06T12:45:00+00:00', 'Due in 45 minutes'],
    ['2026-12-06T17:59:00+00:00', 'Due in 5 hours'],
    ['2026-12-07T12:00:00+00:00', 'Due in 1 day'],
    ['2026-12-09T23:59:00+01:00', 'Due in 3 days'],
    ['2027-02-06T12:00:00+00:00', 'Due in 2 months'],
    ['2028-12-06T12:00:00+00:00', 'Due in 2 years'],
    ['2026-12-06T10:00:00+00:00', 'Overdue by 2 hours'],
  ])('%s is "%s"', (dueAt, text) => {
    expect(timeUntilDue(dueAt, now, false)).toBe(text);
  });

  it('says a completed task was due, rather than overdue', () => {
    expect(timeUntilDue('2026-12-04T12:00:00+00:00', now, true)).toBe('Was due 2 days ago');
    expect(timeUntilDue('2026-12-08T12:00:00+00:00', now, true)).toBe('Due in 2 days');
  });
});

const settings = {
  timeZone: 'Europe/Prague',
  dateFormat: 'monthNameDayYear',
  timeFormat: 'twentyFourHour',
  firstDayOfWeek: 'monday',
} as const;

describe('the user’s date format (requirements §13.3)', () => {
  const day = { year: 2026, month: 12, day: 8 };

  it.each([
    ['monthNameDayYear', 'Dec 8, 2026', 'Dec 8'],
    ['dayMonthNameYear', '8 Dec 2026', '8 Dec'],
    ['dayMonthYearDotted', '8. 12. 2026', '8. 12.'],
    ['monthDayYearSlashed', '12/8/2026', '12/8'],
    ['iso', '2026-12-08', '12-08'],
  ] as const)('%s writes "%s", or "%s" without the year', (format, withYear, withoutYear) => {
    expect(formatDay(day, format, true)).toBe(withYear);
    expect(formatDay(day, format, false)).toBe(withoutYear);
  });

  it.each([
    [0, 5, '00:05', '12:05 AM'],
    [9, 30, '09:30', '9:30 AM'],
    [12, 0, '12:00', '12:00 PM'],
    [14, 30, '14:30', '2:30 PM'],
    [23, 59, '23:59', '11:59 PM'],
  ])('%i:%i is %s or %s', (hour, minute, twentyFour, twelve) => {
    expect(formatTimeOfDay(hour, minute, 'twentyFourHour')).toBe(twentyFour);
    expect(formatTimeOfDay(hour, minute, 'twelveHour')).toBe(twelve);
  });

  it('leaves out the year only within the current year on the user’s clock', () => {
    expect(formatDateTime('2026-12-05T14:30:00+01:00', now, settings)).toBe('Dec 5, 14:30');
    expect(formatDateTime('2027-01-05T14:30:00+01:00', now, settings)).toBe('Jan 5, 2027, 14:30');
    expect(formatDateTime('2026-12-05T14:30:00+01:00', now, settings, { year: 'always' })).toBe(
      'Dec 5, 2026, 14:30',
    );
    expect(
      formatDateTime('2026-12-05T14:30:00+01:00', now, {
        ...settings,
        dateFormat: 'iso',
        timeFormat: 'twelveHour',
      }),
    ).toBe('12-05, 2:30 PM');
  });

  it('counts the year where the user is: on New Year’s Eve in UTC it is already next year in Tokyo', () => {
    const newYearsEve = new Date('2026-12-31T20:00:00Z');
    expect(
      formatDateTime('2027-01-01T05:00:00+09:00', newYearsEve, {
        ...settings,
        timeZone: 'Asia/Tokyo',
      }),
    ).toBe('Jan 1, 05:00');
  });

  it('writes the admin area’s dates with their year', () => {
    expect(
      formatDate('2026-12-07T10:00:00+01:00', { ...settings, dateFormat: 'dayMonthYearDotted' }),
    ).toBe('7. 12. 2026');
  });

  it('shows the Regional section’s example with its weekday', () => {
    expect(formatExample({ year: 2026, month: 12, day: 8, hour: 14, minute: 30 }, settings)).toBe(
      'Tue, Dec 8, 2026, 14:30',
    );
  });
});
