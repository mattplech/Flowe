// SPDX-License-Identifier: AGPL-3.0-or-later

import createClient, { type Middleware } from 'openapi-fetch';
import type { components, paths } from './schema.gen';

export type ApiProblem = components['schemas']['ApiProblem'];
export type ErrorCode = ApiProblem['code'];

/** A failed API request, with the server's Problem Details when it sent any (architecture: REST API, Errors). */
export class ApiError extends Error {
  readonly status: number;
  readonly problem: ApiProblem | undefined;

  constructor(status: number, problem: ApiProblem | undefined) {
    super(problem?.title ?? `The server answered ${String(status)}.`);
    this.name = 'ApiError';
    this.status = status;
    this.problem = problem;
  }

  get code(): ErrorCode | undefined {
    return this.problem?.code;
  }

  /** The messages for each invalid field, by the field's name in the request. */
  get fieldErrors(): Record<string, string[]> {
    return Object.fromEntries(
      Object.entries(this.problem?.errors ?? {}).map(([field, errors]) => [
        field,
        errors.map((error) => error.message),
      ]),
    );
  }
}

// The session's CSRF token lives only in memory (ADR 0010): the web app reads it from the
// session, and a reload reads it again.
let csrfToken: string | undefined;

export function setCsrfToken(token: string | undefined) {
  csrfToken = token;
}

const unsafeMethods = new Set(['POST', 'PUT', 'PATCH', 'DELETE']);

const csrf: Middleware = {
  onRequest({ request }) {
    if (csrfToken !== undefined && unsafeMethods.has(request.method)) {
      request.headers.set('X-CSRF-Token', csrfToken);
    }
    return request;
  },
};

/** The typed client for the REST API. Requests go to the page's own origin (requirements §4.3). */
export const api = createClient<paths>({
  baseUrl: globalThis.location.origin,
  // Looked up on every request rather than once, so tests can intercept it.
  fetch: (request) => globalThis.fetch(request),
});
api.use(csrf);

interface FetchResult<T> {
  data?: T;
  error?: unknown;
  response: Response;
}

/** The response's data, or an {@link ApiError} when the request failed. */
export async function unwrap<T>(request: Promise<FetchResult<T>>): Promise<T> {
  const { data, error, response } = await request;
  if (!response.ok) {
    throw new ApiError(response.status, isProblem(error) ? error : undefined);
  }
  return data as T;
}

function isProblem(value: unknown): value is ApiProblem {
  return typeof value === 'object' && value !== null && 'code' in value && 'title' in value;
}
