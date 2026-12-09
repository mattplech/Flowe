// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { Suspense, type ReactNode } from 'react';
import { afterEach, describe, expect, it } from 'vitest';
import { applyAppearance, defaultAppearance } from '../../shared/lib';
import { defaultPreferences, handlers, problem, server } from '../../shared/testing/server';
import { AppearanceSection } from './AppearanceSection';
import { ProfileSection } from './ProfileSection';
import { RegionalSection } from './RegionalSection';

const jana = {
  id: '0193a8a0-0000-7000-8000-000000000001',
  username: 'jana',
  displayName: 'Jana Nováková',
  systemPermissions: [],
  avatar: null,
  preferences: defaultPreferences,
};

function renderSection(section: ReactNode) {
  server.use(handlers.signedIn());
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  render(
    <QueryClientProvider client={queryClient}>
      <Suspense>{section}</Suspense>
    </QueryClientProvider>,
  );
  return userEvent.setup();
}

afterEach(() => {
  applyAppearance(defaultAppearance);
  localStorage.clear();
});

describe('the Appearance section', () => {
  it('applies a choice at once and keeps it on this device only', async () => {
    let sent = false;
    server.use(
      http.patch('*/api/v1/me/preferences', () => {
        sent = true;
        return HttpResponse.json(jana);
      }),
    );
    const user = renderSection(<AppearanceSection />);

    await user.click(await screen.findByRole('radio', { name: 'Dark' }));
    await user.click(screen.getByRole('radio', { name: 'Compact' }));

    expect(document.documentElement.dataset.theme).toBe('dark');
    expect(document.documentElement.dataset.density).toBe('compact');
    expect(screen.getByRole('radio', { name: 'Dark' })).toHaveProperty('checked', true);
    expect(JSON.parse(localStorage.getItem('flowe.appearance') ?? 'null')).toEqual({
      theme: 'dark',
      cardDensity: 'compact',
      reduceMotion: 'system',
    });
    expect(sent).toBe(false);
  });
});

describe('the Regional section', () => {
  it('shows the example in the chosen formats', async () => {
    server.use(
      http.patch('*/api/v1/me/preferences', () =>
        HttpResponse.json({
          ...jana,
          preferences: { ...defaultPreferences, timeFormat: 'twelveHour' },
        }),
      ),
    );
    const user = renderSection(<RegionalSection />);

    expect(await screen.findByText('Tue, Dec 8, 2026, 14:30')).toBeDefined();
    await user.click(screen.getByRole('radio', { name: '12-hour' }));

    expect(await screen.findByText('Tue, Dec 8, 2026, 2:30 PM')).toBeDefined();
  });

  it('goes back and says why when the server refuses a change', async () => {
    server.use(
      http.patch('*/api/v1/me/preferences', () =>
        problem(503, 'server.busy', 'The server is busy. Try again in a moment.'),
      ),
    );
    const user = renderSection(<RegionalSection />);

    await user.click(await screen.findByRole('radio', { name: '12-hour' }));

    expect(await screen.findByRole('alert')).toHaveProperty(
      'textContent',
      'The server is busy. Try again in a moment.',
    );
    expect(screen.getByRole('radio', { name: '24-hour' })).toHaveProperty('checked', true);
    expect(screen.getByText('Tue, Dec 8, 2026, 14:30')).toBeDefined();
  });

  it('offers the time zones with their offsets, narrowed by typing', async () => {
    let sent: unknown;
    server.use(
      http.patch('*/api/v1/me/preferences', async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({
          ...jana,
          preferences: { ...defaultPreferences, timeZone: 'Asia/Tokyo' },
        });
      }),
    );
    const user = renderSection(<RegionalSection />);

    const field = await screen.findByRole('combobox', { name: 'Time zone' });
    expect((field as HTMLInputElement).value).toMatch(/^Europe\/Prague \(UTC\+0[12]:00\)$/u);
    await user.clear(field);
    await user.type(field, 'tokyo');
    await user.click(await screen.findByRole('option', { name: /^Asia\/Tokyo/u }));

    await waitFor(() => {
      expect(sent).toEqual({ timeZone: 'Asia/Tokyo' });
    });
  });
});

describe('the Profile section', () => {
  it('saves the display name and shows the username it can’t change', async () => {
    let sent: unknown;
    server.use(
      http.patch('*/api/v1/me/profile', async ({ request }) => {
        sent = await request.json();
        return HttpResponse.json({ ...jana, displayName: 'Jana Svobodová' });
      }),
    );
    const user = renderSection(<ProfileSection />);

    const name = await screen.findByRole('textbox', { name: 'Display name' });
    await user.clear(name);
    await user.type(name, 'Jana Svobodová');
    await user.click(screen.getByRole('button', { name: 'Save' }));

    await waitFor(() => {
      expect(sent).toEqual({ displayName: 'Jana Svobodová' });
    });
    expect(screen.getByRole('textbox', { name: 'Username' })).toHaveProperty('readOnly', true);
  });

  it('shows the server’s reason for a refused display name under the field', async () => {
    server.use(
      http.patch('*/api/v1/me/profile', () =>
        HttpResponse.json(
          {
            type: 'urn:flowe:error:validation.failed',
            title: 'One or more fields are invalid.',
            status: 400,
            code: 'validation.failed',
            errors: { displayName: [{ code: 'required', message: 'Enter a display name.' }] },
            traceId: 'trace',
          },
          { status: 400, headers: { 'Content-Type': 'application/problem+json' } },
        ),
      ),
    );
    const user = renderSection(<ProfileSection />);

    await user.clear(await screen.findByRole('textbox', { name: 'Display name' }));
    await user.click(screen.getByRole('button', { name: 'Save' }));

    expect(await screen.findByText('Enter a display name.')).toBeDefined();
  });

  it('offers to upload an image while the user has no avatar, and to change or remove one', async () => {
    server.use(
      http.delete('*/api/v1/me/avatar', () => HttpResponse.json(jana)),
      http.get('*/api/v1/session', () =>
        HttpResponse.json({
          user: { ...jana, avatar: { fileId: 'large-id', thumbnailFileId: 'small-id' } },
          csrfToken: 'csrf-token',
        }),
      ),
    );
    const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
    render(
      <QueryClientProvider client={queryClient}>
        <Suspense>
          <ProfileSection />
        </Suspense>
      </QueryClientProvider>,
    );
    const user = userEvent.setup();

    expect(await screen.findByRole('button', { name: 'Change avatar' })).toBeDefined();
    await user.click(screen.getByRole('button', { name: 'Remove' }));

    expect(await screen.findByRole('button', { name: 'Upload image' })).toBeDefined();
    expect(screen.queryByRole('button', { name: 'Remove' })).toBeNull();
  });
});
