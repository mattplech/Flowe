// SPDX-License-Identifier: AGPL-3.0-or-later

import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { http, HttpResponse } from 'msw';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { defaultRegionalSettings, RegionalSettingsProvider } from '../../shared/lib';
import { server } from '../../shared/testing/server';
import { renderWithRouter } from '../../shared/testing/withRouter';
import { ActivityDialog } from './ActivityDialog';
import type { ActivityEntry } from './api';
import { change, entry, mira, tomas } from './fixtures';

const today = entry({
  action: 'task.moved',
  occurredAt: '2026-12-11T14:32:00+01:00',
  changes: [change('column', 'In progress', 'Review')],
});
const earlier = entry({
  action: 'column.created',
  occurredAt: '2026-12-07T17:44:00+01:00',
  task: null,
  target: { type: 'column', id: 'column-1', label: 'QA', user: null },
});

/** Serves the log, and records the filters of each request. */
function serve(items: ActivityEntry[]) {
  const requests: URLSearchParams[] = [];
  server.use(
    http.get('*/api/v1/projects/WEB/activity', ({ request }) => {
      const query = new URL(request.url).searchParams;
      requests.push(query);
      return HttpResponse.json({ items: query.has('group') ? [] : items, nextCursor: null });
    }),
  );
  return requests;
}

async function open() {
  const queryClient = new QueryClient({ defaultOptions: { queries: { retry: false } } });
  await renderWithRouter(
    <QueryClientProvider client={queryClient}>
      <RegionalSettingsProvider
        settings={{ ...defaultRegionalSettings, timeZone: 'Europe/Prague' }}
      >
        <ActivityDialog
          project={{ key: 'WEB', name: 'Website relaunch' }}
          members={[mira, tomas]}
          now={new Date()}
          onClose={vi.fn()}
        />
      </RegionalSettingsProvider>
    </QueryClientProvider>,
  );
  return screen.getByRole('dialog', { name: 'Activity' });
}

describe('the activity log (requirements §10.1)', () => {
  beforeEach(() => {
    vi.useFakeTimers({ toFake: ['Date'] });
    vi.setSystemTime(new Date('2026-12-11T15:00:00Z'));
    // jsdom lays nothing out: the list gets the size of the dialog's, so its rows render.
    vi.spyOn(HTMLElement.prototype, 'clientHeight', 'get').mockReturnValue(700);
    vi.spyOn(HTMLElement.prototype, 'clientWidth', 'get').mockReturnValue(670);
  });

  afterEach(() => {
    vi.useRealTimers();
    vi.restoreAllMocks();
  });

  it('lists the entries newest first under their days, with links to tasks', async () => {
    serve([today, earlier]);

    const dialog = await open();

    expect(await within(dialog).findByRole('heading', { name: 'Today' })).toBeTruthy();
    expect(within(dialog).getByRole('heading', { name: 'Mon, Dec 7' })).toBeTruthy();
    expect(within(dialog).getByRole('link', { name: 'WEB-42' }).getAttribute('href')).toBe(
      '/p/WEB?task=WEB-42',
    );
    expect(within(dialog).getByText('14:32')).toBeTruthy();
    expect(within(dialog).getByText(/added the column/)).toBeTruthy();
  });

  it('asks for the chosen group, and explains an empty result with a way back', async () => {
    const requests = serve([today, earlier]);
    const user = userEvent.setup();
    const dialog = await open();
    await within(dialog).findByRole('heading', { name: 'Today' });

    await user.click(within(dialog).getByRole('button', { name: /Action/ }));
    await user.click(await screen.findByRole('option', { name: 'Columns' }));

    expect(await within(dialog).findByText('No activity matches these filters.')).toBeTruthy();
    expect(
      within(dialog).getByText('Nobody has changed any columns in this project.'),
    ).toBeTruthy();
    expect(requests.at(-1)?.get('group')).toBe('columns');

    await user.click(within(dialog).getByRole('button', { name: 'Clear filters' }));

    await waitFor(() => {
      expect(requests.at(-1)?.has('group')).toBe(false);
    });
    expect(await within(dialog).findByRole('heading', { name: 'Today' })).toBeTruthy();
  });
});
