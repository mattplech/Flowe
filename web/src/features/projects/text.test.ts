// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { count, editedAgo, homeSummary } from './text';

const now = new Date('2026-11-28T12:00:00Z');

function minutesBefore(minutes: number): string {
  return new Date(now.getTime() - minutes * 60_000).toISOString();
}

describe('editedAgo', () => {
  it.each([
    [0, 'Edited just now'],
    [0.5, 'Edited just now'],
    [5, 'Edited 5 minutes ago'],
    [60, 'Edited 1 hour ago'],
    [3 * 60, 'Edited 3 hours ago'],
    [24 * 60, 'Edited yesterday'],
    [4 * 24 * 60, 'Edited 4 days ago'],
    [8 * 24 * 60, 'Edited last week'],
    [15 * 24 * 60, 'Edited 2 weeks ago'],
    [400 * 24 * 60, 'Edited last year'],
  ])('%s minutes ago reads "%s"', (minutes, text) => {
    expect(editedAgo(minutesBefore(minutes), now)).toBe(text);
  });

  it('treats a time in the future, from a clock that is off, as just now', () => {
    expect(editedAgo(minutesBefore(-3), now)).toBe('Edited just now');
  });
});

describe('count', () => {
  it('uses the singular for one', () => {
    expect(count(1, 'task')).toBe('1 task');
    expect(count(0, 'task')).toBe('0 tasks');
    expect(count(32, 'task')).toBe('32 tasks');
  });
});

describe('homeSummary', () => {
  it('says what is waiting for the user', () => {
    expect(homeSummary(3, 7)).toBe('You have 3 pending invitations and 7 tasks due this week.');
    expect(homeSummary(1, 0)).toBe('You have 1 pending invitation.');
    expect(homeSummary(0, 1)).toBe('You have 1 task due this week.');
  });

  it('shows the tagline when nothing is waiting', () => {
    expect(homeSummary(0, 0)).toBe('A little focus. A fresh idea. Let’s make something great.');
  });
});
