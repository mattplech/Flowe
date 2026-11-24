// SPDX-License-Identifier: AGPL-3.0-or-later

import { http, HttpResponse } from 'msw';
import { afterEach, describe, expect, it } from 'vitest';
import { problem, server } from '../testing/server';
import { api, ApiError, setCsrfToken, unwrap } from './client';

describe('the API client', () => {
  afterEach(() => {
    setCsrfToken(undefined);
  });

  it('sends the session’s CSRF token with requests that change something', async () => {
    let header: string | null = null;
    server.use(
      http.delete('*/api/v1/session', ({ request }) => {
        header = request.headers.get('X-CSRF-Token');
        return new HttpResponse(null, { status: 204 });
      }),
    );
    setCsrfToken('csrf-token');

    await unwrap(api.DELETE('/api/v1/session'));

    expect(header).toBe('csrf-token');
  });

  it('never sends the token with requests that only read', async () => {
    let header: string | null = 'not checked';
    server.use(
      http.get('*/api/v1/system/status', ({ request }) => {
        header = request.headers.get('X-CSRF-Token');
        return HttpResponse.json({ setupRequired: false, sourceCodeUrl: 'https://example.com' });
      }),
    );
    setCsrfToken('csrf-token');

    await unwrap(api.GET('/api/v1/system/status'));

    expect(header).toBeNull();
  });

  it('turns Problem Details into an error with the code and every field’s messages', async () => {
    server.use(
      http.post('*/api/v1/setup', () =>
        problem(400, 'validation.failed', 'One or more fields are invalid.', {
          username: [{ code: 'too_short', message: 'At least 3 characters.' }],
        }),
      ),
    );

    const error = await unwrap(
      api.POST('/api/v1/setup', {
        body: { setupCode: '', username: 'j', displayName: '', password: '', timeZone: 'UTC' },
      }),
    ).catch((caught: unknown) => caught);

    expect(error).toBeInstanceOf(ApiError);
    expect((error as ApiError).code).toBe('validation.failed');
    expect((error as ApiError).fieldErrors).toEqual({ username: ['At least 3 characters.'] });
  });
});
