// SPDX-License-Identifier: AGPL-3.0-or-later

import { ApiError } from './client';

/** The server's errors for each field, for the form to show next to them. */
export function fieldErrorsOf(error: unknown): Record<string, string[]> {
  return error instanceof ApiError ? error.fieldErrors : {};
}

/**
 * A message about the whole form: the server's own sentence, unless the fields already explain
 * the error. Requests that never reached the server get a message of their own.
 */
export function formErrorOf(error: unknown): string | undefined {
  if (error === null || error === undefined) {
    return undefined;
  }
  if (!(error instanceof ApiError)) {
    return 'Flowe can’t be reached. Check your connection and try again.';
  }
  return Object.keys(error.fieldErrors).length > 0 ? undefined : error.message;
}

/**
 * For a `concurrency.conflict`, the entity as it is now, in the shape its endpoint returns it, so
 * the user can see the other change (requirements §9.1); for any other error, `undefined`.
 */
export function conflictOf(error: unknown): unknown {
  return error instanceof ApiError && error.code === 'concurrency.conflict'
    ? (error.problem?.current ?? undefined)
    : undefined;
}

/** A column or tag in the trash, as a refused name names it. */
export interface ItemInTrash {
  id: string;
  name: string;
}

/**
 * For `column.name_in_trash` and `tag.name_in_trash`, the item in the trash that has the name, so
 * the user can be offered to restore it (requirements §8.2, §8.6); for any other error, `undefined`.
 */
export function itemInTrashOf(error: unknown): ItemInTrash | undefined {
  return error instanceof ApiError &&
    (error.code === 'column.name_in_trash' || error.code === 'tag.name_in_trash')
    ? ((error.problem?.current ?? undefined) as ItemInTrash | undefined)
    : undefined;
}
