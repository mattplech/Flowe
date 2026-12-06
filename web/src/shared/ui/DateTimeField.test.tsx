// SPDX-License-Identifier: AGPL-3.0-or-later

import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { describe, expect, it, vi } from 'vitest';
import { DateTimeField } from './DateTimeField';

describe('DateTimeField', () => {
  it('goes on to the next part of the date with Enter, as Next on a phone does', async () => {
    const user = userEvent.setup();
    render(<DateTimeField label="Due date" name="dueAt" value={null} onChange={vi.fn()} />);
    const segments = screen.getAllByRole('spinbutton');
    const month = segments[0];
    const day = segments[1];
    const minute = segments.at(-1);

    month?.focus();
    await user.keyboard('{Enter}');

    expect(document.activeElement).toBe(day);
    expect(month?.getAttribute('enterkeyhint')).toBe('next');
    expect(minute?.getAttribute('enterkeyhint')).toBe('done');
  });
});
