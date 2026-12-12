// SPDX-License-Identifier: AGPL-3.0-or-later

import { http, HttpResponse, type JsonBodyType } from 'msw';
import { setupServer } from 'msw/node';
import type { ApiProblem, ErrorCode } from '../api';

/** The preferences of a new account, as the session reports them. */
export const defaultPreferences = {
  timeZone: 'Europe/Prague',
  dateFormat: 'monthNameDayYear',
  timeFormat: 'twentyFourHour',
  firstDayOfWeek: 'monday',
} as const;

/** The API as the tests see it: each test sets the answers it needs (Vitest only). */
export const server = setupServer();

export const sourceCodeUrl = 'https://github.com/mattplech/Flowe/tree/abc123';
export const version = '0.1.0';

export function problem(
  status: number,
  code: ErrorCode,
  title: string,
  errors?: ApiProblem['errors'],
): HttpResponse<JsonBodyType> {
  return HttpResponse.json(
    {
      type: `urn:flowe:error:${code}`,
      title,
      status,
      code,
      errors: errors ?? null,
      traceId: 'test',
    },
    { status, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

/** A 409 `concurrency.conflict`, with the entity as someone else left it (requirements §9.1). */
export function conflict(current: JsonBodyType): HttpResponse<JsonBodyType> {
  return HttpResponse.json(
    {
      type: 'urn:flowe:error:concurrency.conflict',
      title: 'Someone else changed this in the meantime.',
      status: 409,
      code: 'concurrency.conflict',
      errors: null,
      traceId: 'test',
      current,
    },
    { status: 409, headers: { 'Content-Type': 'application/problem+json' } },
  );
}

export const handlers = {
  status: (
    setupRequired: boolean,
    passwordMinStrength = 3,
    registration: 'inviteOnly' | 'open' = 'inviteOnly',
    demo = false,
  ) =>
    http.get('*/api/v1/system/status', () =>
      HttpResponse.json({
        setupRequired,
        sourceCodeUrl,
        passwordMinStrength,
        version,
        changelogUrl: `${sourceCodeUrl}/CHANGELOG.md`,
        documentationUrl: `${sourceCodeUrl}/docs`,
        registration,
        demo,
      }),
    ),
  /** A signed-in user with the User role and the default preferences; `systemPermissions` makes them an admin. */
  signedIn: (displayName = 'Jana Nováková', systemPermissions: string[] = []) =>
    http.get('*/api/v1/session', () =>
      HttpResponse.json({
        user: {
          id: '0193a8a0-0000-7000-8000-000000000001',
          username: 'jana',
          displayName,
          systemPermissions,
          avatar: null,
          preferences: defaultPreferences,
        },
        csrfToken: 'csrf-token',
      }),
    ),
  /** The signed-in user's pending project invitations; none by default. */
  invitations: (invitations: JsonBodyType[] = []) =>
    http.get('*/api/v1/me/invitations', () => HttpResponse.json(invitations)),
  /** The signed-in user's projects; none by default. */
  projects: (projects: JsonBodyType[] = []) =>
    http.get('*/api/v1/projects', () => HttpResponse.json(projects)),
  signedOut: () =>
    http.get('*/api/v1/session', () =>
      problem(401, 'auth.unauthenticated', 'Sign in to continue.'),
    ),
};
