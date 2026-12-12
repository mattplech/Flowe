// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { daysLeft } from './trash/TrashPage';
import { canSeeTrash } from './trashApi';

describe('the trash', () => {
  it('is open to users who see tasks, columns or tags there (requirements §8.8)', () => {
    expect(canSeeTrash(['view', 'deleteTask'])).toBe(true);
    expect(canSeeTrash(['view', 'manageColumns'])).toBe(true);
    expect(canSeeTrash(['view', 'manageTags'])).toBe(true);
    expect(canSeeTrash(['view', 'createTask', 'updateTask'])).toBe(false);
  });

  it('counts the days until permanent deletion, a part of a day as a day', () => {
    const now = new Date('2026-12-10T12:00:00Z');

    expect(daysLeft('2027-01-08T12:00:00Z', now)).toBe('29 days left');
    expect(daysLeft('2026-12-11T09:00:00Z', now)).toBe('1 day left');
    expect(daysLeft('2026-12-10T11:00:00Z', now)).toBe('Deleted within the hour');
  });
});
