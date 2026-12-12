// SPDX-License-Identifier: AGPL-3.0-or-later

import { infiniteQueryOptions } from '@tanstack/react-query';
import { api, unwrap, type components } from '../../shared/api';

export type ActivityEntry = components['schemas']['ActivityEntry'];
export type ActivityChange = components['schemas']['ActivityChange'];
export type ActivityPerson = components['schemas']['Person'];

/**
 * The groups of the action type filter (requirements §10.1), as the API names them. Trash holds
 * moving tasks, columns and tags to the trash, restoring them and deleting them permanently.
 */
export type ActivityGroup = 'tasks' | 'columns' | 'members' | 'project' | 'tags' | 'trash';

/** Which entries the activity log lists; each part left out matches every entry. */
export interface ActivityQuery {
  user?: string | undefined;
  group?: ActivityGroup | undefined;
  /** The first day, `2026-12-01`, in the user's time zone. */
  from?: string | undefined;
  /** The last day, included. */
  to?: string | undefined;
}

/** The project's log with its filters, a page of 50 entries at a time, newest first. */
export function activityQuery(projectKey: string, query: ActivityQuery) {
  const project = projectKey.toUpperCase();
  return infiniteQueryOptions({
    queryKey: ['activity', project, query],
    queryFn: ({ pageParam }) =>
      unwrap(
        api.GET('/api/v1/projects/{project}/activity', {
          params: {
            path: { project },
            query: {
              ...withoutEmpty(query),
              ...(pageParam === undefined ? {} : { cursor: pageParam }),
            },
          },
        }),
      ),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
  });
}

/** A task's history, newest first, with the number of its entries. */
export function taskHistoryQuery(taskKey: string) {
  const task = taskKey.toUpperCase();
  return infiniteQueryOptions({
    queryKey: ['task-history', task],
    queryFn: ({ pageParam }) =>
      unwrap(
        api.GET('/api/v1/tasks/{task}/history', {
          params: { path: { task }, query: pageParam === undefined ? {} : { cursor: pageParam } },
        }),
      ),
    initialPageParam: undefined as string | undefined,
    getNextPageParam: (page) => page.nextCursor ?? undefined,
  });
}

function withoutEmpty(query: ActivityQuery): Record<string, string> {
  return Object.fromEntries(
    Object.entries(query).filter((entry): entry is [string, string] => entry[1] !== undefined),
  );
}
