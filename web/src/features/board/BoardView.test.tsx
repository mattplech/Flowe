// SPDX-License-Identifier: AGPL-3.0-or-later

import { act, render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { beforeEach, describe, expect, it, vi } from 'vitest';
import type { Board, BoardColumn, BoardTask, Permission } from './api';
import { BoardView, type BoardViewProps } from './BoardView';
import { boardModel, useDragState } from './dnd/dragStore';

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
      favorite: false,
    },
    columns: [
      column('1', 'To Do', { color: 'blue' }),
      column('2', 'In Progress', { color: 'amber' }),
      column('3', 'Done', { color: 'green', isDone: true }),
    ],
    tasks: [],
    tags: [],
    members: [],
    permissions,
    sortModes: {},
  };
}

function task(key: string, columnId: string, overrides: Partial<BoardTask> = {}): BoardTask {
  return {
    id: `task-${key}`,
    key,
    columnId,
    orderKey: 'a0',
    title: `Task ${key}`,
    descriptionPreview: '',
    priority: 'normal',
    dueAt: null,
    createdAt: '2026-12-01T09:00:00+01:00',
    updatedAt: '2026-12-04T10:00:00+01:00',
    completedAt: null,
    assignees: [],
    tags: [],
    revision: 1,
    ...overrides,
  };
}

function handlers() {
  return {
    onNewTask: vi.fn(),
    onOpenTask: vi.fn(),
    onMoveTask: vi.fn(),
    onMoveColumn: vi.fn(),
    onAddColumn: vi.fn(),
    onDeleteColumn: vi.fn(),
    onSortModeChange: vi.fn(),
    columnActions: {
      onRename: vi.fn(() => Promise.resolve<string | undefined>(undefined)),
      onRecolor: vi.fn(),
      onMove: vi.fn(),
    },
  };
}

function renderBoard(props: Partial<BoardViewProps> = {}) {
  const callbacks = handlers();
  render(<BoardView board={sampleBoard()} now={now} {...callbacks} {...props} />);
  return callbacks;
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

  it('shows the members, which open the Members dialog, and Invite with ManageMembers', async () => {
    const members = ['Jana Nováková', 'Tom Reyes'].map((displayName, index) => ({
      id: `user-${String(index)}`,
      username: `user${String(index)}`,
      displayName,
      avatar: null,
      role: index === 0 ? ('owner' as const) : ('member' as const),
      canBeAssigned: true,
      joinedAt: '2026-12-01T09:00:00Z',
    }));
    const onOpenMembers = vi.fn();
    renderBoard({ board: { ...sampleBoard(), members }, onOpenMembers });

    await userEvent.click(screen.getByRole('button', { name: 'Members: 2 members' }));
    expect(onOpenMembers).toHaveBeenLastCalledWith(false);
    await userEvent.click(screen.getByRole('button', { name: 'Invite' }));
    expect(onOpenMembers).toHaveBeenLastCalledWith(true);
  });

  it('offers no Invite without ManageMembers', () => {
    renderBoard({ board: sampleBoard(['view']), onOpenMembers: vi.fn() });

    expect(screen.getByRole('button', { name: 'Members: 0 members' })).toBeDefined();
    expect(screen.queryByRole('button', { name: 'Invite' })).toBeNull();
  });

  it('offers Leave project in the options menu to everyone but the Owner', async () => {
    const onLeave = vi.fn();
    const { unmount } = render(<BoardView board={sampleBoard()} now={now} {...handlers()} />);
    expect(screen.queryByRole('button', { name: 'Options for Website relaunch' })).toBeNull();
    unmount();

    renderBoard({ onLeave });
    await userEvent.click(screen.getByRole('button', { name: 'Options for Website relaunch' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Leave project' }));

    expect(onLeave).toHaveBeenCalled();
  });

  it('opens Project details from the project’s name and the options menu, and the settings from the menu', async () => {
    const onOpenDetails = vi.fn();
    const onOpenSettings = vi.fn();
    renderBoard({ onOpenDetails, onOpenSettings });

    // The name is one button with the icon; the key isn't part of it.
    await userEvent.click(
      screen.getByRole('button', { name: 'Project details, Website relaunch' }),
    );
    expect(onOpenDetails).toHaveBeenCalledOnce();

    await userEvent.click(screen.getByRole('button', { name: 'Options for Website relaunch' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Project details' }));
    expect(onOpenDetails).toHaveBeenCalledTimes(2);

    await userEvent.click(screen.getByRole('button', { name: 'Options for Website relaunch' }));
    await userEvent.click(screen.getByRole('menuitem', { name: 'Project settings' }));
    expect(onOpenSettings).toHaveBeenCalledOnce();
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

  it('moves an empty column to the trash at once and asks first for one with tasks', async () => {
    const board = sampleBoard();
    board.columns = board.columns.map((candidate) =>
      candidate.id === '1' ? { ...candidate, taskCount: 2 } : candidate,
    );
    const { onDeleteColumn } = renderBoard({ board });

    await userEvent.click(
      within(await openMenu('In Progress')).getByRole('menuitem', { name: 'Delete column' }),
    );
    expect(onDeleteColumn).toHaveBeenCalledWith(expect.objectContaining({ id: '2' }));
    expect(screen.queryByRole('dialog')).toBeNull();

    await userEvent.click(
      within(await openMenu('To Do')).getByRole('menuitem', { name: 'Delete column' }),
    );
    const dialog = screen.getByRole('dialog', { name: 'Delete column?' });
    expect(dialog.textContent).toContain('2 tasks go to the trash');
    await userEvent.click(within(dialog).getByRole('button', { name: 'Cancel' }));
    expect(onDeleteColumn).toHaveBeenCalledTimes(1);

    await userEvent.click(
      within(await openMenu('To Do')).getByRole('menuitem', { name: 'Delete column' }),
    );
    await userEvent.click(screen.getByRole('button', { name: 'Delete column' }));

    expect(onDeleteColumn).toHaveBeenLastCalledWith(expect.objectContaining({ id: '1' }));
  });

  it('opens the trash from the header’s Trash button', async () => {
    const onOpenTrash = vi.fn();
    renderBoard({ onOpenTrash });

    await userEvent.click(screen.getByRole('button', { name: 'Trash' }));
    expect(onOpenTrash).toHaveBeenCalledOnce();
  });

  it('offers the notice’s own action, such as restoring a column in the trash', async () => {
    const onPress = vi.fn();
    renderBoard({
      notice: {
        message: 'A column named “Review” is in the trash.',
        action: { label: 'Restore it', onPress },
      },
    });

    await userEvent.click(screen.getByRole('button', { name: 'Restore it' }));

    expect(onPress).toHaveBeenCalledOnce();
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

  it('shows a column someone else changed with Reload, Overwrite and Dismiss', async () => {
    const conflict = { onReload: vi.fn(), onOverwrite: vi.fn() };
    const onDismissNotice = vi.fn();
    renderBoard({
      notice: {
        conflict: {
          subject: 'the column “To Do”',
          changes: [{ label: 'Name', value: 'Backlog' }],
          ...conflict,
        },
      },
      onDismissNotice,
    });

    const alert = screen.getByRole('alert');
    expect(alert.textContent).toContain('Someone else changed the column “To Do” in the meantime.');
    expect(alert.textContent).toContain('NameBacklog');
    await userEvent.click(within(alert).getByRole('button', { name: 'Overwrite' }));
    await userEvent.click(within(alert).getByRole('button', { name: 'Reload' }));
    await userEvent.click(within(alert).getByRole('button', { name: 'Dismiss' }));

    expect(conflict.onOverwrite).toHaveBeenCalledOnce();
    expect(conflict.onReload).toHaveBeenCalledOnce();
    expect(onDismissNotice).toHaveBeenCalledOnce();
  });

  it('saves a new name as a change of the column as it was when renaming started', async () => {
    const callbacks = handlers();
    const board = sampleBoard();
    const { rerender } = render(<BoardView board={board} now={now} {...callbacks} />);
    await userEvent.click(
      within(await openMenu('To Do')).getByRole('menuitem', { name: 'Rename column' }),
    );

    // The board is loaded again meanwhile, with someone else's change to the column.
    const reloaded = {
      ...board,
      columns: board.columns.map((column) =>
        column.id === '1'
          ? { ...column, color: 'rose' as const, version: column.version + 1 }
          : column,
      ),
    };
    rerender(<BoardView board={reloaded} now={now} {...callbacks} />);
    const field = screen.getByRole('textbox', { name: 'Column name' });
    await userEvent.clear(field);
    await userEvent.type(field, 'Backlog{Enter}');

    expect(callbacks.columnActions.onRename).toHaveBeenCalledWith(
      board.columns.find((column) => column.id === '1'),
      'Backlog',
    );
  });

  it('lists each column’s cards in manual order', () => {
    const board = sampleBoard();
    board.tasks = [
      task('WEB-1', '1', { orderKey: 'a2', title: 'Second' }),
      task('WEB-2', '1', { orderKey: 'a1', title: 'First' }),
      task('WEB-3', '2', { title: 'Elsewhere' }),
    ];
    renderBoard({ board });

    const toDo = screen.getByRole('list', { name: 'Tasks in To Do' });
    expect(
      within(toDo)
        .getAllByRole('button')
        .map((card) => card.getAttribute('aria-label')),
    ).toEqual(['WEB-2: First', 'WEB-1: Second']);
  });

  it('shows the priority, task key, last change, preview and due date on a card', () => {
    const board = sampleBoard();
    board.tasks = [
      task('WEB-7', '1', {
        priority: 'high',
        descriptionPreview: 'Self-hosted vs. Cloud comparison table',
        dueAt: '2026-12-04T18:00:00+01:00',
      }),
    ];
    renderBoard({ board });

    const card = screen.getByRole('button', { name: 'WEB-7: Task WEB-7' });
    expect(within(card).getByRole('img', { name: 'High priority' })).toBeTruthy();
    expect(card.textContent).toContain('Edited 3 hours ago');
    expect(card.textContent).toContain('Self-hosted vs. Cloud comparison table');
    expect(card.textContent).toContain('Due soon: Dec 4, 18:00');
  });

  it('shows a card’s tags from the board’s tags, in the order they were added', () => {
    const board = sampleBoard();
    board.tags = [
      { id: 'tag-content', name: 'Content', color: 'green', version: 1, revision: 1 },
      { id: 'tag-copy', name: 'Copy', color: 'violet', version: 1, revision: 1 },
    ];
    board.tasks = [task('WEB-7', '1', { tags: ['tag-copy', 'tag-content'] })];
    renderBoard({ board });

    const card = screen.getByRole('button', { name: 'WEB-7: Task WEB-7' });
    const tags = within(card).getByRole('list', { name: 'Tags' });
    expect(
      within(tags)
        .getAllByRole('listitem')
        .map((item) => item.textContent),
    ).toEqual(['Copy', 'Content']);
  });

  it('shows cards in the done column compactly, with when they were completed', () => {
    const board = sampleBoard();
    board.tasks = [
      task('WEB-8', '3', {
        descriptionPreview: 'Hidden when done',
        dueAt: '2026-12-01T12:00:00+01:00',
        completedAt: '2026-12-04T12:00:00+01:00',
      }),
    ];
    renderBoard({ board });

    const card = screen.getByRole('button', { name: 'WEB-8: Task WEB-8' });
    expect(card.textContent).toContain('Completed 1 hour ago');
    expect(card.textContent).not.toContain('Hidden when done');
    expect(card.textContent).not.toContain('Overdue');
  });

  it('opens a task by clicking its card or pressing Enter on it', async () => {
    const board = sampleBoard();
    board.tasks = [task('WEB-9', '1')];
    const { onOpenTask } = renderBoard({ board });
    const card = screen.getByRole('button', { name: 'WEB-9: Task WEB-9' });

    await userEvent.click(card);
    card.focus();
    await userEvent.keyboard('{Enter}');

    expect(onOpenTask).toHaveBeenCalledTimes(2);
    expect(onOpenTask).toHaveBeenLastCalledWith(board.tasks[0]);
  });

  it('offers "New task" in every column but the done column, with CreateTask', async () => {
    const { onNewTask } = renderBoard();

    expect(screen.getAllByRole('button', { name: /^New task/ })).toHaveLength(2);
    await userEvent.click(screen.getByRole('button', { name: 'New task in In Progress' }));
    expect(onNewTask).toHaveBeenCalledWith(expect.objectContaining({ name: 'In Progress' }));
  });

  it('offers no "New task" without CreateTask', () => {
    renderBoard({ board: sampleBoard(['view']) });

    expect(screen.queryByRole('button', { name: /^New task/ })).toBeNull();
  });

  it('turns a drop into the neighbours the server places the task between', () => {
    const board = sampleBoard();
    board.tasks = [
      task('WEB-1', '1', { orderKey: 'a1' }),
      task('WEB-2', '1', { orderKey: 'a2' }),
      task('WEB-3', '2', { orderKey: 'a1' }),
    ];
    const { onMoveTask } = renderBoard({ board });

    // WEB-1 dropped below WEB-2 in its own column, then at the top of In Progress.
    boardModel()?.onMoveTask('task-WEB-1', '1', 1);
    boardModel()?.onMoveTask('task-WEB-1', '2', 0);

    expect(onMoveTask).toHaveBeenNthCalledWith(1, {
      taskId: 'task-WEB-1',
      columnId: '1',
      after: 'task-WEB-2',
      before: undefined,
    });
    expect(onMoveTask).toHaveBeenNthCalledWith(2, {
      taskId: 'task-WEB-1',
      columnId: '2',
      after: undefined,
      before: 'task-WEB-3',
    });
  });

  it('offers every member the sort menu, with the mode in use checked', async () => {
    const board = { ...sampleBoard(['view']), sortModes: { '1': 'dueDate' as const } };
    const { onSortModeChange } = renderBoard({ board });

    await userEvent.click(screen.getByRole('button', { name: 'Sort column To Do' }));
    const menu = screen.getByRole('menu');
    const items = within(menu).getAllByRole('menuitemradio');
    expect(items.map((item) => item.textContent)).toEqual([
      'Manual',
      'Title A–Z',
      'Title Z–A',
      'Newest first',
      'Oldest first',
      'Recently updated',
      'Due date',
      'Priority',
    ]);
    expect(
      within(menu).getByRole('menuitemradio', { name: 'Due date' }).getAttribute('aria-checked'),
    ).toBe('true');

    await userEvent.click(within(menu).getByRole('menuitemradio', { name: 'Priority' }));
    expect(onSortModeChange).toHaveBeenCalledWith(expect.objectContaining({ id: '1' }), 'priority');
  });

  it('shows a sorted column’s cards in its sort mode, with a note that says so', () => {
    const board = { ...sampleBoard(), sortModes: { '1': 'titleAscending' as const } };
    board.tasks = [
      task('WEB-1', '1', { orderKey: 'a1', title: 'Banana' }),
      task('WEB-2', '1', { orderKey: 'a2', title: 'Apple' }),
      task('WEB-3', '2', { orderKey: 'a1', title: 'Zebra' }),
      task('WEB-4', '2', { orderKey: 'a2', title: 'Ant' }),
    ];
    renderBoard({ board });

    const cardsIn = (column: string) =>
      within(screen.getByRole('list', { name: `Tasks in ${column}` }))
        .getAllByRole('button')
        .map((card) => card.getAttribute('aria-label'));
    expect(cardsIn('To Do')).toEqual(['WEB-2: Apple', 'WEB-1: Banana']);
    expect(cardsIn('In Progress')).toEqual(['WEB-3: Zebra', 'WEB-4: Ant']);
    expect(screen.getByText('Sorted by title, A–Z')).toBeDefined();
    expect(screen.getAllByText(/^Sorted/)).toHaveLength(1);
  });

  it('sends a task dropped into a sorted column to the bottom of the manual order, where the sort shows it', () => {
    const board = { ...sampleBoard(), sortModes: { '2': 'priority' as const } };
    board.tasks = [
      task('WEB-1', '1', { orderKey: 'a1', priority: 'high' }),
      task('WEB-2', '2', { orderKey: 'a1', priority: 'critical' }),
      task('WEB-3', '2', { orderKey: 'a2', priority: 'low' }),
    ];
    const { onMoveTask } = renderBoard({ board });

    expect(boardModel()?.landingIndex('task-WEB-1', '2')).toBe(1);
    boardModel()?.onMoveTask('task-WEB-1', '2', 1);

    expect(onMoveTask).toHaveBeenCalledWith({ taskId: 'task-WEB-1', columnId: '2' });
    expect(boardModel()?.columns.get('2')?.isSorted).toBe(true);
    expect(boardModel()?.columns.get('1')?.isSorted).toBe(false);
  });

  it('offers to switch a column to manual after its cards were reordered by dragging', async () => {
    const onSortModeChange = vi.fn();
    renderBoard({ board: { ...sampleBoard(), sortModes: { '1': 'dueDate' } }, onSortModeChange });

    act(() => {
      useDragState.setState({ sortNoticeColumnId: '1' });
    });
    expect(screen.getByText(/is sorted: Due date\./).closest('[role="status"]')).not.toBeNull();
    await userEvent.click(screen.getByRole('button', { name: 'Switch to manual' }));

    expect(onSortModeChange).toHaveBeenCalledWith(expect.objectContaining({ id: '1' }), 'manual');
    expect(screen.queryByRole('button', { name: 'Switch to manual' })).toBeNull();
  });

  it('stars the project, and shows no star to someone who isn’t a member', async () => {
    const onFavoriteChange = vi.fn();
    const { unmount } = render(
      <BoardView
        board={sampleBoard()}
        now={now}
        {...handlers()}
        onFavoriteChange={onFavoriteChange}
      />,
    );
    await userEvent.click(screen.getByRole('button', { name: 'Favorite Website relaunch' }));
    expect(onFavoriteChange).toHaveBeenCalledWith(true);
    unmount();

    render(<BoardView board={sampleBoard()} now={now} {...handlers()} />);
    expect(screen.queryByRole('button', { name: 'Favorite Website relaunch' })).toBeNull();
  });

  it('lets the other cards glide while one is dragged, but never the dragged card itself', () => {
    const board = sampleBoard();
    board.tasks = [task('WEB-1', '1', { orderKey: 'a1' }), task('WEB-2', '1', { orderKey: 'a2' })];
    renderBoard({ board });
    // By its task ID: the dragged card's slot is hidden from screen readers while it is dragged.
    const slotOf = (key: string) => document.querySelector(`[data-slot-id="task-${key}"]`);
    expect(slotOf('WEB-2')?.hasAttribute('data-animated')).toBe(false);

    act(() => {
      useDragState.setState({
        drag: {
          taskId: 'task-WEB-1',
          sourceColumnId: '1',
          originIndex: 0,
          mode: 'pointer',
          target: { columnId: '1', index: 1 },
          slotSize: 100,
          width: 260,
          height: 92,
          phase: 'dragging',
          refusedReorder: false,
        },
      });
    });
    // The dragged card's slot jumps to its new place when the drop lands, under the overlay.
    expect(slotOf('WEB-1')?.hasAttribute('data-animated')).toBe(false);
    expect(slotOf('WEB-2')?.hasAttribute('data-animated')).toBe(true);

    act(() => {
      useDragState.setState({ drag: null });
    });
    expect(slotOf('WEB-2')?.hasAttribute('data-animated')).toBe(false);
  });

  it('turns a column dropped by its header into its neighbours, never past the done column', () => {
    const { onMoveColumn } = renderBoard();

    boardModel()?.onMoveColumn('2', 0);

    expect(onMoveColumn).toHaveBeenCalledWith(expect.objectContaining({ id: '2' }), {
      after: undefined,
      before: '1',
    });
  });

  it('lets cards be dragged with UpdateTask, and only opened without it', () => {
    const board = sampleBoard();
    board.tasks = [task('WEB-1', '1')];
    const { unmount } = render(<BoardView board={board} now={now} {...handlers()} />);
    expect(
      screen.getByRole('button', { name: /^WEB-1/ }).getAttribute('aria-roledescription'),
    ).toBe('draggable');
    unmount();

    render(<BoardView board={{ ...board, permissions: ['view'] }} now={now} {...handlers()} />);
    expect(
      screen.getByRole('button', { name: /^WEB-1/ }).getAttribute('aria-roledescription'),
    ).toBeNull();
  });
});
