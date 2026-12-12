// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import {
  Fragment,
  useEffect,
  useLayoutEffect,
  useMemo,
  useRef,
  useState,
  type RefObject,
} from 'react';
import { Button as AriaButton } from 'react-aria-components';
import { count, prefersReducedMotion, timeAgo } from '../../shared/lib';
import {
  accentClass,
  Alert,
  AvatarStack,
  Button,
  CircleCheckIcon,
  CollapseIcon,
  ConflictNotice,
  Dialog,
  DialogButtons,
  ExpandIcon,
  IconButton,
  IconToggleButton,
  InviteIcon,
  phoneQuery,
  PlusIcon,
  ProjectIcon,
  SortIcon,
  StarIcon,
  TrashIcon,
  useMediaQuery,
  VisuallyHidden,
  type ConflictChange,
} from '../../shared/ui';
import { ProjectOptionsMenu } from '../projects';
import {
  inManualOrder,
  sortModeOf,
  type Board,
  type BoardColumn,
  type BoardTask,
  type TaskMove,
} from './api';
import styles from './Board.module.css';
import { ColumnCards } from './ColumnCards';
import { ColumnHeader, type ColumnActions } from './ColumnHeader';
import { DragAndDrop } from './dnd/DragAndDrop';
import { setBoardModel, useDragState } from './dnd/dragStore';
import { neighboursAt } from './dnd/placement';
import { CardOverlay, ColumnMarker, ColumnOverlay, DragAnnouncer } from './DragOverlays';
import { BoardMembersProvider } from './members';
import { BoardTagsProvider } from './tags';
import { SortNotice } from './SortNotice';
import { sortedIndex, sortNotes, sortTasks, type SortMode } from './sorting';
import { useDoneColumnCollapsed } from './useDoneColumnCollapsed';

/**
 * A message about the last change that didn't go through, with Reload when the board is out of
 * date; or, for an edit refused because someone else changed the item meanwhile, their changes
 * with Reload and Overwrite (requirements §9.1).
 */
export type BoardNotice =
  | {
      message: string;
      onReload?: (() => void) | undefined;
      /** Another way out, such as restoring the column in the trash whose name was asked for (§8.2). */
      action?: { label: string; onPress: () => void } | undefined;
      conflict?: undefined;
    }
  | { conflict: BoardConflict };

/** An edit someone else's change got in the way of, as the conflict notice shows it. */
export interface BoardConflict {
  /** What was changed, such as "the column “Review”". */
  subject: string;
  changes: readonly ConflictChange[];
  onReload: () => void;
  onOverwrite: () => void;
}

export interface BoardViewProps {
  board: Board;
  now: Date;
  /** Opens the Members dialog (requirements §7.4), on its invite step for "Invite". */
  onOpenMembers?: ((invite: boolean) => void) | undefined;
  /** "Leave project" in the options menu; without it, the user can't leave: they are the Owner. */
  onLeave?: (() => void) | undefined;
  /** Opens Project details: the project's icon and name, and the options menu (requirements §7.1, §8.1). */
  onOpenDetails?: (() => void) | undefined;
  /** "Project settings" in the options menu, for users who may open them. */
  onOpenSettings?: (() => void) | undefined;
  /** "Activity" in the options menu, for users who may read the activity log (requirements §10.1). */
  onOpenActivity?: (() => void) | undefined;
  /** Opens the trash view, for users who see anything there (requirements §8.1, §8.8). */
  onOpenTrash?: (() => void) | undefined;
  /**
   * The star beside the project's name (requirements §13.8). Without it there is no star: favorites
   * are a member's, so someone who views the project without being a member has none.
   */
  onFavoriteChange?: ((favorite: boolean) => void) | undefined;
  /** Sets the user's own sort mode of a column (requirements §8.4). */
  onSortModeChange: (column: BoardColumn, mode: SortMode) => void;
  notice?: BoardNotice | undefined;
  onDismissNotice?: () => void;
  onAddColumn: () => void;
  isAddingColumn?: boolean;
  /**
   * Moves a column to the trash: at once when it is empty, after the user has confirmed it when it
   * holds tasks (requirements §8.11).
   */
  onDeleteColumn: (column: BoardColumn) => void;
  columnActions: Omit<ColumnActions, 'onDelete'>;
  /** A column to scroll into view, such as one just added. */
  revealColumnId?: string | undefined;
  /** Opens the create-task dialog for a column (CreateTask). */
  onNewTask: (column: BoardColumn) => void;
  /** Opens a task's detail dialog. */
  onOpenTask: (task: BoardTask) => void;
  /** Moves a task that was dropped somewhere else (UpdateTask, requirements §8.4). */
  onMoveTask: (move: TaskMove) => void;
  /** Moves a column that was dragged by its header (ManageColumns, requirements §8.2). */
  onMoveColumn: (
    column: BoardColumn,
    neighbours: { after: string | undefined; before: string | undefined },
  ) => void;
}

/**
 * A project's board (requirements §8.1): the project at the top, then its columns side by side.
 * The done column is pinned to the right edge, where it can be collapsed; the other columns
 * scroll sideways and end with "Add column". On phones, one column fills the screen, the columns
 * are swiped, and tabs above them show which one is in view (requirements §13.5).
 *
 * Each column lists its tasks' cards below "New task", which every column but the done column has:
 * in manual order, or in the user's own sort mode, which a note below "New task" names
 * (requirements §8.4). With UpdateTask, cards are dragged within and between columns (requirements
 * §8.5); a card dropped into a sorted column lands where the sort puts it, and reordering a sorted
 * column is refused with a popup that offers to switch it to manual. With ManageColumns, columns
 * are dragged by their header (requirements §8.2). The header shows the star, the members'
 * avatars, which open the Members dialog, "Invite" with ManageMembers and the project's options
 * menu (requirements §8.1). Filters and presence join the board with the steps that bring them;
 * until then their controls are hidden.
 */
export function BoardView({
  board,
  now,
  onOpenMembers,
  onLeave,
  onOpenDetails,
  onOpenSettings,
  onOpenActivity,
  onOpenTrash,
  onFavoriteChange,
  onSortModeChange,
  notice,
  onDismissNotice,
  onAddColumn,
  isAddingColumn = false,
  onDeleteColumn,
  columnActions,
  revealColumnId,
  onNewTask,
  onOpenTask,
  onMoveTask,
  onMoveColumn,
}: BoardViewProps) {
  const isPhone = useMediaQuery(phoneQuery);
  const [doneCollapsed, setDoneCollapsed] = useDoneColumnCollapsed();
  const [deleting, setDeleting] = useState<BoardColumn>();
  const scrollerRef = useRef<HTMLDivElement>(null);
  const [inView, setInView] = useState<string>();
  const updateFade = useScrollFade(scrollerRef);

  const canManage = board.permissions.includes('manageColumns');
  const canCreateTasks = board.permissions.includes('createTask');
  const canMoveTasks = board.permissions.includes('updateTask');
  const tasksByColumn = byColumn(board.tasks);
  const tasksById = new Map(board.tasks.map((task) => [task.id, task]));
  // Each column's tasks as the user sees them: in manual order, or in their sort mode (§8.4).
  const shownByColumn = new Map(
    board.columns.map((column) => [
      column.id,
      sortTasks(tasksByColumn.get(column.id) ?? [], sortModeOf(board, column.id)),
    ]),
  );
  const sortNoticeColumnId = useDragState((state) => state.sortNoticeColumnId);
  const sortNoticeColumn = board.columns.find((column) => column.id === sortNoticeColumnId);
  const open = board.columns.filter((column) => !column.isDone);
  const dragging = useDragState((state) => state.drag !== null || state.columnDrag !== null);
  const movingColumnId = useDragState((state) => state.columnDrag?.columnId);
  const tags = useMemo(() => new Map(board.tags.map((tag) => [tag.id, tag])), [board.tags]);
  const members = useMemo(
    () => new Map(board.members.map((member) => [member.id, member])),
    [board.members],
  );

  // The drag controller works from the data the board shows, and hands drops back to be saved.
  useLayoutEffect(() => {
    setBoardModel({
      columnOrder: board.columns.map((column) => column.id),
      columns: new Map(
        board.columns.map((column) => [
          column.id,
          {
            name: column.name,
            isDone: column.isDone,
            isSorted: sortModeOf(board, column.id) !== 'manual',
            taskIds: (shownByColumn.get(column.id) ?? []).map((task) => task.id),
          },
        ]),
      ),
      taskKeys: new Map(board.tasks.map((task) => [task.id, task.key])),
      landingIndex: (taskId, columnId) => {
        const task = tasksById.get(taskId);
        const others = (shownByColumn.get(columnId) ?? []).filter((other) => other.id !== taskId);
        // Moving to another column counts as an update (the move's optimistic update does the same).
        const moved =
          task === undefined || task.columnId === columnId
            ? task
            : { ...task, updatedAt: new Date().toISOString() };
        return moved === undefined
          ? others.length
          : sortedIndex(others, moved, sortModeOf(board, columnId));
      },
      onMoveTask: (taskId, columnId, index) => {
        if (sortModeOf(board, columnId) !== 'manual') {
          // Into a sorted column, a task goes to the bottom of the manual order (requirements §8.4).
          onMoveTask({ taskId, columnId });
          return;
        }
        const rest = (tasksByColumn.get(columnId) ?? [])
          .map((task) => task.id)
          .filter((id) => id !== taskId);
        onMoveTask({ taskId, columnId, ...neighboursAt(rest, index) });
      },
      onMoveColumn: (columnId, index) => {
        const column = open.find((candidate) => candidate.id === columnId);
        if (column !== undefined) {
          const rest = open.filter((other) => other !== column).map((other) => other.id);
          onMoveColumn(column, neighboursAt(rest, index));
        }
      },
    });
  });
  useEffect(
    () => () => {
      setBoardModel(null);
    },
    [],
  );
  const done = board.columns.find((column) => column.isDone);
  const last = open.at(-1);
  const settle = useBackFromDone(scrollerRef, last?.id);
  const actions: ColumnActions = {
    ...columnActions,
    onDelete: (column) => {
      if (column.taskCount === 0) {
        onDeleteColumn(column);
      } else {
        setDeleting(column);
      }
    },
  };

  useEffect(() => {
    if (revealColumnId !== undefined) {
      document.getElementById(columnElementId(revealColumnId))?.scrollIntoView({
        block: 'nearest',
        inline: 'nearest',
        behavior: prefersReducedMotion() ? 'auto' : 'smooth',
      });
    }
  }, [revealColumnId]);

  const renderColumn = (column: BoardColumn, index: number) => (
    <BoardColumnView
      key={column.id}
      column={column}
      canManage={canManage}
      canMoveLeft={!column.isDone && index > 0}
      canMoveRight={!column.isDone && index < open.length - 1}
      actions={actions}
      tasks={shownByColumn.get(column.id) ?? []}
      sortMode={sortModeOf(board, column.id)}
      onSortModeChange={(mode) => {
        onSortModeChange(column, mode);
      }}
      now={now}
      canMoveTasks={canMoveTasks}
      isMoving={column.id === movingColumnId}
      onNewTask={canCreateTasks && !column.isDone ? onNewTask : undefined}
      onOpenTask={onOpenTask}
      collapse={
        column.isDone && !isPhone
          ? () => {
              setDoneCollapsed(true);
            }
          : undefined
      }
    />
  );

  return (
    // The board fills the window, so its columns never scroll out of view with the page (§8.1).
    <BoardMembersProvider value={members}>
      <BoardTagsProvider value={tags}>
        <DragAndDrop>
          <div className={styles.page} data-fills-viewport>
            <BoardHeader
              board={board}
              now={now}
              onOpenMembers={onOpenMembers}
              onLeave={onLeave}
              onOpenDetails={onOpenDetails}
              onOpenSettings={onOpenSettings}
              onOpenActivity={onOpenActivity}
              onOpenTrash={onOpenTrash}
              onFavoriteChange={onFavoriteChange}
            />
            {notice?.conflict !== undefined ? (
              <div className={styles.notice}>
                <ConflictNotice {...notice.conflict} onDismiss={onDismissNotice} />
              </div>
            ) : (
              notice !== undefined && (
                <div className={styles.notice}>
                  <Alert className={styles.noticeRow}>
                    <span className={styles.noticeText}>{notice.message}</span>
                    {notice.action !== undefined && (
                      <Button variant="secondary" onPress={notice.action.onPress}>
                        {notice.action.label}
                      </Button>
                    )}
                    {notice.onReload !== undefined && (
                      <Button variant="secondary" onPress={notice.onReload}>
                        Reload
                      </Button>
                    )}
                    {onDismissNotice !== undefined && (
                      <Button variant="quiet" onPress={onDismissNotice}>
                        Dismiss
                      </Button>
                    )}
                  </Alert>
                </div>
              )
            )}
            {isPhone && (
              <ColumnTabs
                columns={board.columns}
                inView={inView ?? board.columns[0]?.id}
                onSelect={(column) => {
                  // Each column scrolls to where it snaps: the first to the start, the done column to
                  // the end, the others to the centre, between their neighbours.
                  const index = board.columns.indexOf(column);
                  document.getElementById(columnElementId(column.id))?.scrollIntoView({
                    block: 'nearest',
                    inline: index === 0 ? 'start' : column.isDone ? 'end' : 'center',
                    behavior: prefersReducedMotion() ? 'auto' : 'smooth',
                  });
                }}
                {...(canManage ? { onAddColumn, isAddingColumn } : {})}
              />
            )}
            <div className={styles.board} data-dragging={dragging || undefined}>
              <div
                ref={scrollerRef}
                data-board-scroller
                className={clsx(styles.scroller, !isPhone && styles.fades)}
                onScroll={() => {
                  updateFade();
                  if (isPhone) {
                    setInView(columnInView(scrollerRef.current, board.columns));
                    settle();
                  }
                }}
              >
                {open.slice(0, -1).map(renderColumn)}
                {/*
                 * The last column and "Add column" form one group. On phones it is one snap area, in
                 * which the board scrolls freely, and near the done column the button slides beneath
                 * the column (requirements §13.5); on desktops the group adds nothing.
                 */}
                <div className={styles.lastGroup}>
                  {last !== undefined && renderColumn(last, open.length - 1)}
                  {canManage && (
                    <button
                      type="button"
                      className={styles.addColumn}
                      aria-label="Add column"
                      title="Add column"
                      disabled={isAddingColumn}
                      onClick={onAddColumn}
                    >
                      <PlusIcon size={20} aria-hidden />
                    </button>
                  )}
                </div>
                {isPhone && done !== undefined && (
                  <>
                    <span className={styles.separator} />
                    {renderColumn(done, open.length)}
                  </>
                )}
                <ColumnMarker />
              </div>
              {!isPhone && done !== undefined && (
                <>
                  <span className={styles.separator} />
                  {doneCollapsed ? (
                    <CollapsedDoneColumn
                      column={done}
                      onExpand={() => {
                        setDoneCollapsed(false);
                      }}
                    />
                  ) : (
                    renderColumn(done, open.length)
                  )}
                </>
              )}
            </div>
            <Dialog
              title="Delete column?"
              isOpen={deleting !== undefined}
              onClose={() => {
                setDeleting(undefined);
              }}
              footer={
                <DialogButtons>
                  <Button
                    variant="secondary"
                    onPress={() => {
                      setDeleting(undefined);
                    }}
                  >
                    Cancel
                  </Button>
                  <Button
                    variant="danger"
                    onPress={() => {
                      if (deleting !== undefined) {
                        onDeleteColumn(deleting);
                      }
                      setDeleting(undefined);
                    }}
                  >
                    Delete column
                  </Button>
                </DialogButtons>
              }
            >
              <p className={styles.dialogText}>
                “<bdi>{deleting?.name}</bdi>” and its {count(deleting?.taskCount ?? 0, 'task')} go
                to the trash, where they can be restored for 30 days.
              </p>
            </Dialog>
            {sortNoticeColumn !== undefined && (
              <SortNotice
                column={sortNoticeColumn}
                mode={sortModeOf(board, sortNoticeColumn.id)}
                onSwitchToManual={() => {
                  onSortModeChange(sortNoticeColumn, 'manual');
                }}
              />
            )}
            <CardOverlay tasks={tasksById} now={now} />
            <ColumnOverlay columns={board.columns} />
            <DragAnnouncer />
          </div>
        </DragAndDrop>
      </BoardTagsProvider>
    </BoardMembersProvider>
  );
}

/**
 * The project's icon, name and key, and a line about it (requirements §8.1). The description is
 * shown only in Project details, which the icon and the name open: one button, the name, whose
 * target stretches over the icon. The key and the star aren't part of it.
 */
function BoardHeader({
  board,
  now,
  onOpenMembers,
  onLeave,
  onOpenDetails,
  onOpenSettings,
  onOpenActivity,
  onOpenTrash,
  onFavoriteChange,
}: {
  board: Board;
  now: Date;
  onOpenMembers?: ((invite: boolean) => void) | undefined;
  onLeave?: (() => void) | undefined;
  onOpenDetails?: (() => void) | undefined;
  onOpenSettings?: (() => void) | undefined;
  onOpenActivity?: (() => void) | undefined;
  onOpenTrash?: (() => void) | undefined;
  onFavoriteChange?: ((favorite: boolean) => void) | undefined;
}) {
  const { project } = board;
  const canInvite = board.permissions.includes('manageMembers');
  return (
    <header className={styles.projectHeader}>
      <span className={clsx(styles.projectIcon, accentClass(project.color))}>
        <ProjectIcon size={24} aria-hidden />
      </span>
      <div className={styles.titleRow}>
        <h1 className={styles.projectName}>
          {onOpenDetails === undefined ? (
            <bdi>{project.name}</bdi>
          ) : (
            <AriaButton
              className={clsx(styles.detailsButton)}
              aria-label={`Project details, ${project.name}`}
              onPress={onOpenDetails}
            >
              <bdi>{project.name}</bdi>
            </AriaButton>
          )}
        </h1>
        <span className={styles.projectKey}>{project.key}</span>
        {onFavoriteChange !== undefined && (
          <IconToggleButton
            aria-label={`Favorite ${project.name}`}
            isSelected={project.favorite}
            onChange={onFavoriteChange}
            className={styles.favorite}
          >
            <StarIcon size={18} fill={project.favorite ? 'currentColor' : 'none'} />
          </IconToggleButton>
        )}
      </div>
      <p className={styles.meta}>
        {count(project.taskCount, 'task')} · {count(project.memberCount, 'member')} · Updated{' '}
        {timeAgo(project.lastChangedAt, now)}
      </p>
      {(onOpenMembers !== undefined || onOpenTrash !== undefined) && (
        <div className={styles.team}>
          {/* Named by its text rather than aria-label, which would leave out the initials it shows. */}
          {onOpenMembers !== undefined && (
            <AriaButton
              className={clsx(styles.membersButton)}
              onPress={() => {
                onOpenMembers(false);
              }}
            >
              <AvatarStack users={board.members} max={5} size="large" />
              <VisuallyHidden>{`Members: ${count(board.members.length, 'member')}`}</VisuallyHidden>
            </AriaButton>
          )}
          <span className={styles.teamButtons}>
            {canInvite && onOpenMembers !== undefined && (
              <Button
                variant="secondary"
                onPress={() => {
                  onOpenMembers(true);
                }}
              >
                <InviteIcon size={16} aria-hidden />
                Invite
              </Button>
            )}
            {onOpenTrash !== undefined && (
              <Button variant="secondary" onPress={onOpenTrash}>
                <TrashIcon size={16} aria-hidden />
                Trash
              </Button>
            )}
          </span>
        </div>
      )}
      <div className={styles.options}>
        <ProjectOptionsMenu
          projectName={project.name}
          onDetails={onOpenDetails}
          onActivity={onOpenActivity}
          onSettings={onOpenSettings}
          onLeave={onLeave}
        />
      </div>
    </header>
  );
}

/** One column of the board: its header, "New task", and its cards, which scroll on their own. */
function BoardColumnView({
  column,
  canManage,
  canMoveLeft,
  canMoveRight,
  actions,
  tasks,
  sortMode,
  onSortModeChange,
  now,
  canMoveTasks,
  isMoving,
  onNewTask,
  onOpenTask,
  collapse,
}: {
  column: BoardColumn;
  canManage: boolean;
  canMoveLeft: boolean;
  canMoveRight: boolean;
  actions: ColumnActions;
  /** The column's tasks as the user sees them, in their sort mode. */
  tasks: readonly BoardTask[];
  sortMode: SortMode;
  onSortModeChange: (mode: SortMode) => void;
  now: Date;
  canMoveTasks: boolean;
  /** Being dragged by its header. */
  isMoving: boolean;
  onNewTask: ((column: BoardColumn) => void) | undefined;
  onOpenTask: (task: BoardTask) => void;
  collapse?: (() => void) | undefined;
}) {
  return (
    <section
      id={columnElementId(column.id)}
      aria-label={column.isDone ? `${column.name}, the done column` : column.name}
      data-column-id={column.id}
      data-moving={isMoving || undefined}
      className={clsx(styles.column, column.isDone && styles.doneColumn)}
    >
      <ColumnHeader
        column={column}
        canManage={canManage}
        canMoveLeft={canMoveLeft}
        canMoveRight={canMoveRight}
        actions={actions}
        // The done column's header can't be dragged: it stays the last column (requirements §8.2).
        isMovable={canManage && !column.isDone}
        sortMode={sortMode}
        onSortModeChange={onSortModeChange}
        extra={
          collapse !== undefined && (
            <IconButton aria-label={`Collapse ${column.name}`} onPress={collapse}>
              <CollapseIcon size={16} />
            </IconButton>
          )
        }
      />
      {onNewTask !== undefined && (
        <button
          type="button"
          className={styles.newTask}
          aria-label={`New task in ${column.name}`}
          onClick={() => {
            onNewTask(column);
          }}
        >
          <PlusIcon size={16} aria-hidden />
          New task
        </button>
      )}
      {sortMode !== 'manual' && (
        <p className={styles.sortNote}>
          <SortIcon size={14} aria-hidden />
          {sortNotes[sortMode]}
        </p>
      )}
      <ColumnCards
        column={column}
        tasks={tasks}
        now={now}
        canMove={canMoveTasks}
        onOpenTask={onOpenTask}
      />
    </section>
  );
}

/** The done column folded into a strip at the board's right edge (requirements §8.1). */
function CollapsedDoneColumn({ column, onExpand }: { column: BoardColumn; onExpand: () => void }) {
  return (
    <section
      id={columnElementId(column.id)}
      aria-label={`${column.name}, the done column, collapsed`}
      className={styles.collapsedDone}
    >
      <IconButton aria-label={`Expand ${column.name}`} onPress={onExpand}>
        <ExpandIcon size={16} />
      </IconButton>
      <CircleCheckIcon size={16} className={styles.doneIcon} aria-hidden />
      <span className={styles.collapsedName}>
        <bdi>{column.name}</bdi>
      </span>
      <span className={styles.count} title={count(column.taskCount, 'task')}>
        {column.taskCount}
      </span>
    </section>
  );
}

/** Phones: one tab per column, the done column's last and green; a tab scrolls to its column. */
export function ColumnTabs<
  T extends Pick<BoardColumn, 'id' | 'name' | 'color' | 'isDone' | 'taskCount'>,
>({
  columns,
  inView,
  onSelect,
  onAddColumn,
  isAddingColumn = false,
}: {
  columns: readonly T[];
  inView: string | undefined;
  onSelect: (column: T) => void;
  /** With ManageColumns: "Add column" at the end of the tabs, before the done column's (§8.2). */
  onAddColumn?: () => void;
  isAddingColumn?: boolean;
}) {
  return (
    <nav aria-label="Columns" className={styles.tabs}>
      {columns.map((column) => (
        <Fragment key={column.id}>
          {column.isDone && onAddColumn !== undefined && (
            <button
              type="button"
              className={styles.addTab}
              aria-label="Add column"
              disabled={isAddingColumn}
              onClick={onAddColumn}
            >
              <PlusIcon size={16} aria-hidden />
            </button>
          )}
          {column.isDone && <span className={styles.tabDivider} />}
          <button
            type="button"
            className={clsx(styles.tab, column.isDone && styles.doneTab)}
            aria-current={column.id === inView ? 'true' : undefined}
            onClick={() => {
              onSelect(column);
            }}
          >
            {column.isDone ? (
              <CircleCheckIcon size={14} aria-hidden />
            ) : (
              <span className={clsx(styles.dot, accentClass(column.color))} aria-hidden />
            )}
            <bdi>{column.name}</bdi>
            <span className={styles.count}>{column.taskCount}</span>
          </button>
        </Fragment>
      ))}
    </nav>
  );
}

/** Each column's tasks, in manual order. */
function byColumn(tasks: readonly BoardTask[]): Map<string, BoardTask[]> {
  const columns = new Map<string, BoardTask[]>();
  for (const task of inManualOrder(tasks)) {
    const column = columns.get(task.columnId);
    if (column === undefined) {
      columns.set(task.columnId, [task]);
    } else {
      column.push(task);
    }
  }
  return columns;
}

export function columnElementId(columnId: string): string {
  return `column-${columnId}`;
}

/**
 * The column whose centre is nearest the scroller's, which on phones is the one on screen. It is
 * measured on screen: offsets would be relative to the group that holds the last column.
 */
export function columnInView(
  scroller: HTMLElement | null,
  columns: readonly { id: string }[],
): string | undefined {
  if (scroller === null) {
    return undefined;
  }
  const box = scroller.getBoundingClientRect();
  const centre = box.left + box.width / 2;
  let nearest: { id: string; distance: number } | undefined;
  for (const column of columns) {
    const element = document.getElementById(columnElementId(column.id));
    if (element !== null) {
      const columnBox = element.getBoundingClientRect();
      const distance = Math.abs(columnBox.left + columnBox.width / 2 - centre);
      if (nearest === undefined || distance < nearest.distance) {
        nearest = { id: column.id, distance };
      }
    }
  }
  return nearest?.id;
}

/**
 * The fade at each side of the scrolling columns (requirements §13.1): as wide as the columns
 * hidden on that side, up to 72 px, so it grows and shrinks with the scroll position instead of
 * appearing at once. It is written to CSS variables directly, so scrolling re-renders nothing.
 */
function useScrollFade(scrollerRef: RefObject<HTMLDivElement | null>) {
  const update = () => {
    const scroller = scrollerRef.current;
    if (scroller === null) {
      return;
    }
    const hiddenAfter = scroller.scrollWidth - scroller.clientWidth - scroller.scrollLeft;
    scroller.style.setProperty(
      '--fade-start',
      `${String(Math.min(Math.max(scroller.scrollLeft, 0), fadeWidth))}px`,
    );
    scroller.style.setProperty(
      '--fade-end',
      `${String(Math.min(Math.max(hiddenAfter, 0), fadeWidth))}px`,
    );
  };

  // Resizing the window, or adding and removing columns, changes what is hidden too.
  useEffect(() => {
    const scroller = scrollerRef.current;
    if (scroller === null) {
      return;
    }
    const observer = new ResizeObserver(update);
    observer.observe(scroller);
    for (const child of scroller.children) {
      observer.observe(child);
    }
    update();
    return () => {
      observer.disconnect();
    };
  });

  return update;
}

/** The design's scroll fade, in pixels. */
const fadeWidth = 72;

/**
 * Phones: swiping back from the done column comes to rest on the last ordinary column, centred,
 * not on "Add column" beside it. The two form one snap area that scrolls freely, so CSS alone
 * would stop at its edge, where the button is fully in view (requirements §13.5).
 *
 * Returns the function to call on every scroll; it acts once scrolling has settled.
 */
function useBackFromDone(
  scrollerRef: RefObject<HTMLDivElement | null>,
  lastColumnId: string | undefined,
) {
  const wasAtDone = useRef(false);
  const timer = useRef<ReturnType<typeof setTimeout>>(undefined);

  const onSettled = () => {
    const scroller = scrollerRef.current;
    if (scroller === null) {
      return;
    }
    const atDone = scroller.scrollLeft >= scroller.scrollWidth - scroller.clientWidth - 1;
    const column =
      lastColumnId === undefined ? null : document.getElementById(columnElementId(lastColumnId));
    if (wasAtDone.current && !atDone && column !== null) {
      const box = scroller.getBoundingClientRect();
      const columnBox = column.getBoundingClientRect();
      const offset = columnBox.left + columnBox.width / 2 - (box.left + box.width / 2);
      // Only when the board rests right of the centred column, where the button is in view.
      if (offset < -1) {
        scroller.scrollBy({ left: offset, behavior: prefersReducedMotion() ? 'auto' : 'smooth' });
      }
    }
    wasAtDone.current = atDone;
  };

  return () => {
    clearTimeout(timer.current);
    // Scroll events keep coming while a swipe glides and snaps; a pause means it has settled.
    timer.current = setTimeout(onSettled, 150);
  };
}
