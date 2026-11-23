// SPDX-License-Identifier: AGPL-3.0-or-later

import { createMemoryHistory, RouterProvider } from '@tanstack/react-router';
import { render, screen } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { createAppRouter } from './router';

describe('createAppRouter', () => {
  it('shows the start page at /', async () => {
    const router = createAppRouter(createMemoryHistory({ initialEntries: ['/'] }));

    render(<RouterProvider router={router} />);

    const heading = await screen.findByRole('heading', { name: 'Flowe' });
    expect(heading.tagName).toBe('H1');
  });
});
