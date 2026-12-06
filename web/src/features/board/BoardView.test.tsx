// SPDX-License-Identifier: AGPL-3.0-or-later

import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { Board, BoardColumn, Permission } from './api';
import { BoardView, type BoardViewProps } from './BoardView';

const now = new Date('2026-12-04T12:00:00Z');

function column(id: string, name: string, overrides: Partial<BoardColumn> = {}): BoardColumn {
  return {
    id,
    name,
    color: 'slate',
    isDone: false,
    orderKey: `a${id}`,
    taskCount: 0,
    version: 1,
    revision: 1,
    ...overrides,
  };
}

const owner: Permission[] = [
  'view',
  'createTask',
  'updateTask',
  'deleteTask',
  'manageTags',
  'manageColumns',
  'manageMembers',
  'viewActivityLog',
  'purgeTrash',
  'manageProject',
];

function sampleBoard(permissions: Permission[] = owner): Board {
  return {
    project: {
      id: 'project-web',
      key: 'WEB',
      name: 'Website relaunch',
      description: '# Goal\n\nRebuild **flowe.dev** before the 2.0 release.',
      color: 'blue',
      taskCount: 0,
      memberCount: 7,
      lastChangedAt: '2026-12-04T11:56:00Z',
      version: 1,
    },
    columns: [
      column('1', 'To Do', { color: 'blue' }),
      column('2', 'In Progress', { color: 'amber' }),
      column('3', 'Done', { color: 'green', isDone: true }),
    ],
    permissions,
  };
}

function renderBoard(props: Partial<BoardViewProps> = {}) {
  const handlers = {
    onAddColumn: vi.fn(),
    onDeleteColumn: vi.fn(),
    columnActions: {
      onRename: vi.fn(() => Promise.resolve<string | undefined>(undefined)),
      onRecolor: vi.fn(),
      onMove: vi.fn(),
    },
  };
  render(<BoardView board={sampleBoard()} now={now} {...handlers} {...props} />);
  return handlers;
}

async function openMenu(columnName: string) {
  await userEvent.click(screen.getByRole('button', { name: `Options for column ${columnName}` }));
  return screen.getByRole('menu');
}

function menuItems(menu: HTMLElement) {
  return within(menu)
    .getAllByRole('menuitem')
    .map((item) => item.textContent);
}

describe('the board', () => {
  beforeEach(() => {
    localStorage.clear();
  });

  it('shows the project with its key and a line about it, but not its description', () => {
    renderBoard();

    expect(screen.getByRole('heading', { level: 1, name: 'Website relaunch' })).toBeDefined();
    expect(screen.getByText('WEB')).toBeDefined();
    expect(screen.queryByText(/Rebuild/)).toBeNull();
    expect(screen.getByText('0 tasks · 7 members · Updated 4 minutes ago')).toBeDefined();
  });

  it('shows the columns in order, the done column last', () => {
    renderBoard();

    const names = screen
      .getAllByRole('heading', { level: 2 })
      .map((heading) => heading.textContent);
    expect(names).toEqual(['To Do', 'In Progress', 'Done']);
    expect(screen.getByRole('region', { name: 'Done, the done column' })).toBeDefined();
  });

  it('offers the column menu and "Add column" only with ManageColumns', () => {
    renderBoard({ board: sampleBoard(['view']) });

    expect(screen.queryByRole('button', { name: /^Options for column/ })).toBeNull();
    expect(screen.queryByRole('button', { name: 'Add column' })).toBeNull();
  });

  it('adds a column', async () => {
    const { onAddColumn } = renderBoard();

    await userEvent.click(screen.getByRole('button', { name: 'Add column' }));

    expect(onAddColumn).toHaveBeenCalledOnce();
  });

  it('leaves out moves that aren’t possible, and gives the done column only Rename', async () => {
    renderBoard();

    expect(menuItems(await openMenu('To Do'))).toEqual([
      'Rename column',
      'Change color',
      'Move right',
      'Delete column',
    ]);
    await userEvent.keyboard('{Escape}');
    expect(menuItems(await openMenu('In Progress'))).toEqual([
      'Rename column',
      'Change color',
      'Move left',
      'Delete column',
    ]);
    await userEvent.keyboard('{Escape}');
    expect(menuItems(await openMenu('Done'))).toEqual(['Rename column']);
  });

  it('moves a column', async () => {
    const { columnActions } = renderBoard();

    await userEvent.click(
      within(await openMenu('To Do')).getByRole('menuitem', { name: 'Move right' }),
    );

    expect(columnActions.onMove).toHaveBeenCalledWith(
      expect.objectContaining({ id: '1' }),
      'right',
    );
  });

  it('renames a column in its header: Enter saves, Esc cancels', async () => {
    const { columnActions } = renderBoard();

    await userEvent.click(
      within(await openMenu('To Do')).getByRole('menuitem', { name: 'Rename column' }),
    );
    await userEvent.keyboard('{Escape}');
    expect(screen.queryByRole('textbox', { name: 'Column name' })).toBeNull();

    await userEvent.click(
      within(await openMenu('To Do')).getByRole('menuitem', { name: 'Rename column' }),
    );
    const field = screen.getByRole('textbox', { name: 'Column name' });
    await userEvent.clear(field);
    await userEvent.type(field, 'Backlog{Enter}');

    expect(columnActions.onRename).toHaveBeenCalledWith(
      expect.objectContaining({ id: '1' }),
      'Backlog',
    );
    expect(screen.queryByRole('textbox', { name: 'Column name' })).toBeNull();
  });

  it('renames a column by double-clicking its name with a mouse', async () => {
    vi.stubGlobal('matchMedia', (query: string) => ({
      matches: query.includes('pointer: fine'),
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
    }));
    try {
      const { columnActions } = renderBoard();

      await userEvent.dblClick(screen.getByRole('button', { name: 'In Progress' }));
      const field = screen.getByRole('textbox', { name: 'Column name' });
      await userEvent.clear(field);
      await userEvent.type(field, 'Doing{Enter}');

      expect(columnActions.onRename).toHaveBeenCalledWith(
        expect.objectContaining({ id: '2' }),
        'Doing',
      );
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('renames a column with Enter on its name with a mouse', async () => {
    vi.stubGlobal('matchMedia', () => ({
      matches: true,
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
    }));
    try {
      renderBoard();

      screen.getByRole('button', { name: 'To Do' }).focus();
      await userEvent.keyboard('{Enter}');

      expect(screen.getByRole('textbox', { name: 'Column name' })).toBeDefined();
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('doesn’t rename on a double click without ManageColumns', async () => {
    vi.stubGlobal('matchMedia', () => ({
      matches: true,
      addEventListener: () => undefined,
      removeEventListener: () => undefined,
    }));
    try {
      renderBoard({ board: sampleBoard(['view']) });

      expect(screen.queryByRole('button', { name: 'In Progress' })).toBeNull();
      await userEvent.dblClick(screen.getByRole('heading', { level: 2, name: 'In Progress' }));

      expect(screen.queryByRole('textbox', { name: 'Column name' })).toBeNull();
    } finally {
      vi.unstubAllGlobals();
    }
  });

  it('keeps the field open with the reason when a name is refused', async () => {
    const { columnActions } = renderBoard();
    columnActions.onRename.mockResolvedValueOnce(
      'Another column of this project already has this name.',
    );

    await userEvent.click(
      within(await openMenu('To Do')).getByRole('menuitem', { name: 'Rename column' }),
    );
    const field = screen.getByRole('textbox', { name: 'Column name' });
    await userEvent.clear(field);
    await userEvent.type(field, 'done{Enter}');

    expect((await screen.findByRole('alert')).textContent).toBe(
      'Another column of this project already has this name.',
    );
    expect(field.getAttribute('aria-invalid')).toBe('true');
  });

  it('changes a column’s color', async () => {
    const { columnActions } = renderBoard();

    await userEvent.click(
      within(await openMenu('To Do')).getByRole('menuitem', { name: 'Change color' }),
    );
    await userEvent.click(screen.getByRole('radio', { name: 'Violet' }));

    expect(columnActions.onRecolor).toHaveBeenCalledWith(
      expect.objectContaining({ id: '1' }),
      'violet',
    );
  });

  it('deletes a column only once confirmed', async () => {
    const { onDeleteColumn } = renderBoard();

    await userEvent.click(
      within(await openMenu('In Progress')).getByRole('menuitem', { name: 'Delete column' }),
    );
    const dialog = screen.getByRole('dialog', { name: 'Delete column?' });
    await userEvent.click(within(dialog).getByRole('button', { name: 'Cancel' }));
    expect(onDeleteColumn).not.toHaveBeenCalled();

    await userEvent.click(
      within(await openMenu('In Progress')).getByRole('menuitem', { name: 'Delete column' }),
    );
    await userEvent.click(screen.getByRole('button', { name: 'Delete column' }));

    expect(onDeleteColumn).toHaveBeenCalledWith(expect.objectContaining({ id: '2' }));
  });

  it('collapses the done column and remembers it', async () => {
    renderBoard();

    await userEvent.click(screen.getByRole('button', { name: 'Collapse Done' }));

    expect(screen.getByRole('region', { name: 'Done, the done column, collapsed' })).toBeDefined();
    expect(localStorage.getItem('flowe.board.doneColumnCollapsed')).toBe('true');

    await userEvent.click(screen.getByRole('button', { name: 'Expand Done' }));
    expect(screen.getByRole('region', { name: 'Done, the done column' })).toBeDefined();
  });

  it('offers Reload when the board is out of date', async () => {
    const onReload = vi.fn();
    renderBoard({
      notice: { message: 'Someone else changed this column in the meantime.', onReload },
    });

    expect(screen.getByRole('alert').textContent).toContain('Someone else changed this column');
    await userEvent.click(screen.getByRole('button', { name: 'Reload' }));

    expect(onReload).toHaveBeenCalledOnce();
  });
});
