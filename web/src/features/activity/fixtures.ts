// SPDX-License-Identifier: AGPL-3.0-or-later

import type { ActivityChange, ActivityEntry, ActivityPerson } from './api';

export const mira: ActivityPerson = {
  id: 'mira',
  username: 'mira',
  displayName: 'Mira Kowalski',
  avatar: null,
};
export const tomas: ActivityPerson = {
  id: 'tomas',
  username: 'tomas',
  displayName: 'Tomás Silva',
  avatar: null,
};

/** A change of a field, as the API returns it. */
export function change(
  field: string,
  oldValue: string | null,
  newValue: string | null,
  extra: Partial<ActivityChange> = {},
): ActivityChange {
  return {
    field,
    oldValue,
    newValue,
    valuesOmitted: false,
    oldUser: null,
    newUser: null,
    ...extra,
  };
}

/** An entry of WEB-42 by Mira in the browser, unless told otherwise. */
export function entry(overrides: Partial<ActivityEntry> & { action: string }): ActivityEntry {
  return {
    id: `entry-${overrides.action}-${String(Math.random())}`,
    occurredAt: '2026-12-11T14:32:00+01:00',
    actor: { user: mira, channel: 'browser', clientName: null },
    target: { type: 'task', id: 'task-42', label: 'WEB-42', user: null },
    task: { id: 'task-42', key: 'WEB-42', title: 'Cookie-free analytics', exists: true },
    changes: [],
    ...overrides,
  };
}
