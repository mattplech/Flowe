// SPDX-License-Identifier: AGPL-3.0-or-later

import { CalendarDate } from '@internationalized/date';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { defaultRegionalSettings, type RegionalSettings } from '../../shared/lib';
import { rowsOf } from './days';
import { entry } from './fixtures';
import { emptyExplanation, filtersSummary, queryOf, rangeLabel } from './filters';

const regional: RegionalSettings = { ...defaultRegionalSettings, timeZone: 'Europe/Prague' };

describe('the activity log’s filters (requirements §10.1)', () => {
  beforeEach(() => {
    // 00:30 on Dec 11 in Prague, still Dec 10 in UTC.
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(new Date('2026-12-10T23:30:00Z'));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('turns the presets into days of the user’s calendar, both included', () => {
    expect(queryOf({ range: { kind: 'today' } }, regional.timeZone)).toMatchObject({
      from: '2026-12-11',
      to: '2026-12-11',
    });
    expect(queryOf({ range: { kind: 'last7' } }, regional.timeZone)).toMatchObject({
      from: '2026-12-05',
      to: '2026-12-11',
    });
    expect(queryOf({ range: { kind: 'last30' } }, regional.timeZone)).toMatchObject({
      from: '2026-11-12',
    });
    expect(
      queryOf({ userId: 'mira', group: 'tags', range: { kind: 'any' } }, regional.timeZone),
    ).toEqual({
      user: 'mira',
      group: 'tags',
      from: undefined,
      to: undefined,
    });
  });

  it('shows a custom range in the user’s date format', () => {
    const range = {
      kind: 'custom',
      from: new CalendarDate(2026, 12, 1),
      to: new CalendarDate(2026, 12, 11),
    } as const;

    expect(rangeLabel(range, regional)).toBe('Dec 1 – Dec 11');
    expect(rangeLabel(range, { ...regional, dateFormat: 'iso' })).toBe('12-01 – 12-11');
    expect(rangeLabel({ ...range, from: new CalendarDate(2025, 12, 30) }, regional)).toBe(
      'Dec 30, 2025 – Dec 11, 2026',
    );
  });

  it('sums the filters up on phones and explains an empty result', () => {
    const filters = { userId: 'tomas', range: { kind: 'last7' } } as const;

    expect(filtersSummary({ range: { kind: 'any' } }, undefined, regional)).toBe(
      'All members · All actions · Any time',
    );
    expect(emptyExplanation(filters, 'Tomás Silva', regional)).toBe(
      'Tomás Silva hasn’t changed anything in this project in the last 7 days.',
    );
    expect(
      emptyExplanation({ group: 'columns', range: { kind: 'today' } }, undefined, regional),
    ).toBe('Nobody has changed any columns in this project today.');
  });

  it('groups entries by day under Today, Yesterday and the weekday', () => {
    const rows = rowsOf(
      [
        entry({ action: 'task.created', occurredAt: '2026-12-11T00:10:00+01:00' }),
        entry({ action: 'task.created', occurredAt: '2026-12-10T18:02:00+01:00' }),
        entry({ action: 'task.created', occurredAt: '2026-12-10T09:12:00+01:00' }),
        entry({ action: 'task.created', occurredAt: '2026-12-07T17:44:00+01:00' }),
      ],
      regional,
    );

    expect(rows.map((row) => (row.kind === 'day' ? row.heading : 'entry'))).toEqual([
      'Today',
      'entry',
      'Yesterday',
      'entry',
      'entry',
      'Mon, Dec 7',
      'entry',
    ]);
  });
});
