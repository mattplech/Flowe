// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { timeUntilDue } from './dates';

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
