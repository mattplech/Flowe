// SPDX-License-Identifier: AGPL-3.0-or-later

/** What the board's address can open over it. */
export interface BoardSearch {
  /** The task open in the task detail dialog, by its task key (requirements §8.3). */
  task?: string;
  /** Project details, at `?details` (requirements §7.1). */
  details?: '';
  /** The project settings, at `?settings`. */
  settings?: '';
  /** The project's activity log, at `?activity` (requirements §10.1). */
  activity?: '';
}

/** Keeps the parameters the board knows; `?details`, `?settings` and `?activity` count whatever their value. */
export function validateBoardSearch(search: Record<string, unknown>): BoardSearch {
  return {
    ...(typeof search.task === 'string' && search.task !== '' ? { task: search.task } : {}),
    ...('details' in search ? { details: '' } : {}),
    ...('settings' in search ? { settings: '' } : {}),
    ...('activity' in search ? { activity: '' } : {}),
  };
}
