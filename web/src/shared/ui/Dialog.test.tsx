// SPDX-License-Identifier: AGPL-3.0-or-later

import { render, screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { Button } from './Button';
import { Dialog } from './Dialog';

function Page({ isOpen }: { isOpen: boolean }) {
  return (
    <>
      <input aria-label="Title" />
      <Dialog title="Discard changes?" isOpen={isOpen} onClose={vi.fn()} phoneSheet="bottom">
        <p>Your changes haven’t been saved.</p>
      </Dialog>
    </>
  );
}

describe('Dialog', () => {
  it('takes focus from the field typed in when it opens as a bottom sheet, closing the keyboard', () => {
    const { rerender } = render(<Page isOpen={false} />);
    const field = screen.getByRole('textbox', { name: 'Title' });
    field.focus();
    // Moving focus elsewhere doesn't close the keyboard on every phone; blurring the field does.
    const blur = vi.spyOn(field, 'blur');

    rerender(<Page isOpen />);

    expect(screen.getByRole('dialog', { name: 'Discard changes?' })).toBeDefined();
    expect(blur).toHaveBeenCalled();
    expect(document.activeElement).not.toBe(field);
  });

  it('shows Cancel, the title and its action in the header of a sheet on phones, without the footer', () => {
    vi.stubGlobal('matchMedia', (query: string) => ({
      matches: query === '(max-width: 48rem)',
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
    }));
    try {
      render(
        <Dialog
          title="New project"
          isOpen
          onClose={vi.fn()}
          sheetAction={<Button>Create</Button>}
          sheetNotice={<p role="alert">Something went wrong.</p>}
          footer={<Button>Create project</Button>}
        >
          <p>Form</p>
        </Dialog>,
      );

      const header = screen.getByRole('heading', { name: 'New project' }).parentElement;
      const buttons = [...(header?.querySelectorAll('button') ?? [])].map((b) => b.textContent);
      expect(buttons).toEqual(['Cancel', 'Create']);
      expect(screen.queryByRole('button', { name: 'Close' })).toBeNull();
      expect(screen.queryByRole('button', { name: 'Create project' })).toBeNull();
      expect(screen.getByRole('alert').textContent).toBe('Something went wrong.');
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('keeps the close button and the footer on desktops', () => {
    render(
      <Dialog
        title="New project"
        isOpen
        onClose={vi.fn()}
        sheetAction={<Button>Create</Button>}
        sheetNotice={<p role="alert">Something went wrong.</p>}
        footer={<Button>Create project</Button>}
      >
        <p>Form</p>
      </Dialog>,
    );

    expect(screen.getByRole('button', { name: 'Close' })).toBeDefined();
    expect(screen.getByRole('button', { name: 'Create project' })).toBeDefined();
    expect(screen.queryByRole('button', { name: 'Create' })).toBeNull();
    expect(screen.queryByRole('alert')).toBeNull();
  });
});
