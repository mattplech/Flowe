// SPDX-License-Identifier: AGPL-3.0-or-later

import type { QueryClient } from '@tanstack/react-query';
import { useSuspenseQuery } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import clsx from 'clsx';
import { useRef, useState } from 'react';
import { ApiError } from '../../../shared/api';
import {
  count,
  formatDay,
  prefersReducedMotion,
  timeAgo,
  useRegionalSettings,
  wallClockOf,
} from '../../../shared/lib';
import {
  accentClass,
  Alert,
  AvatarStack,
  Button,
  CircleCheckIcon,
  Dialog,
  DialogButtons,
  DueDate,
  IconButton,
  phoneQuery,
  PriorityIcon,
  ProjectIcon,
  RestoreIcon,
  Select,
  Tag,
  TagList,
  TagsIcon,
  TrashIcon,
  useMediaQuery,
} from '../../../shared/ui';
import { boardQuery, inBoardOrder, type Board, type BoardMember } from '../api';
import boardStyles from '../Board.module.css';
import { ColumnTabs, columnElementId, columnInView } from '../BoardView';
import cardStyles from '../TaskCard.module.css';
import {
  trashQuery,
  useTrashChanges,
  type Deletion,
  type Trash,
  type TrashColumn,
  type TrashTag,
  type TrashTask,
} from '../trashApi';
import { useMinuteClock } from '../useMinuteClock';
import styles from './TrashPage.module.css';

/** Loads the board, for the project and its members, and the trash before the page opens. */
export async function loadTrashPage(queryClient: QueryClient, projectKey: string) {
  await Promise.all([
    queryClient.query({ ...boardQuery(projectKey), staleTime: 'static' }),
    queryClient.query(trashQuery(projectKey)),
  ]);
}

/** What waits for the user's confirmation or choice. */
type Pending =
  | { kind: 'purgeTask'; task: TrashTask }
  | { kind: 'purgeColumn'; column: TrashColumn }
  | { kind: 'purgeTag'; tag: TrashTag }
  | { kind: 'empty' }
  | { kind: 'restoreTask'; task: TrashTask; column: TrashColumn };

/**
 * A project's trash at `/p/{key}/trash` (requirements §8.8): an alternative view of the board,
 * read-only, showing only what is in the trash and what the user may see there. The columns that
 * are in the trash, or hold tasks that are, come in board order; a column in the trash has a light
 * red fill and a dashed red outline, a column on the board looks as it does there. Every deleted
 * item says who deleted it, when, and how many days remain until it is deleted permanently; tasks
 * deleted with their column show the column's. The tags in the trash are a row at the top.
 *
 * Each item is restored with its restore button. A task whose column is in the trash asks whether
 * to restore the column too or to move the task to a column on the board. With PurgeTrash, items
 * are deleted permanently with their delete button, and the whole trash with "Empty trash", each
 * after a confirmation that says what goes (requirements §8.11); "Empty trash" stays in its place,
 * disabled, while the trash is empty.
 */
export function TrashPage({ projectKey }: { projectKey: string }) {
  const navigate = useNavigate();
  const board = useSuspenseQuery(boardQuery(projectKey)).data;
  const trash = useSuspenseQuery(trashQuery(projectKey)).data;
  const key = board.project.key;
  const changes = useTrashChanges(key);
  const now = useMinuteClock();
  const isPhone = useMediaQuery(phoneQuery);
  const scrollerRef = useRef<HTMLDivElement>(null);
  const [inView, setInView] = useState<string>();
  const [pending, setPending] = useState<Pending>();
  const [failure, setFailure] = useState<string>();
  const canPurge = board.permissions.includes('purgeTrash');
  const members = new Map(board.members.map((member) => [member.id, member]));
  const totals = totalsOf(trash);
  const isEmpty = totals.tasks + totals.columns + totals.tags === 0;

  /** Runs a change, closes whatever asked for it, and says why when the server refused it. */
  const run = (change: Promise<unknown>) => {
    setFailure(undefined);
    setPending(undefined);
    change.catch((error: unknown) => {
      setFailure(
        error instanceof ApiError
          ? error.message
          : 'Flowe can’t be reached. Check your connection and try again.',
      );
    });
  };

  const restoreTask = (task: TrashTask, column: TrashColumn) => {
    if (column.deleted === null) {
      run(changes.restoreTask.mutateAsync({ taskKey: task.key }));
    } else {
      setPending({ kind: 'restoreTask', task, column });
    }
  };

  const tabColumns = trash.columns.map((column) => ({ ...column, taskCount: column.tasks.length }));

  return (
    <div className={clsx(boardStyles.page, styles.page)} data-fills-viewport>
      <header className={styles.header}>
        <span className={clsx(boardStyles.projectIcon, accentClass(board.project.color))}>
          <ProjectIcon size={24} aria-hidden />
        </span>
        <div className={styles.heading}>
          <h1 className={styles.title}>Trash</h1>
          {!isEmpty && (
            <p className={styles.description}>
              Each item is deleted permanently 30 days after it was deleted.
            </p>
          )}
          {!isEmpty && (
            <p className={styles.totals}>
              {[
                count(totals.tasks, 'task'),
                count(totals.columns, 'column'),
                count(totals.tags, 'tag'),
              ].join(' · ')}
            </p>
          )}
        </div>
        <div className={styles.actions}>
          <Button
            variant="secondary"
            onPress={() => {
              void navigate({ to: '/p/$key', params: { key } });
            }}
          >
            Back to board
          </Button>
          {canPurge && (
            <Button
              variant="danger"
              isDisabled={isEmpty}
              onPress={() => {
                setPending({ kind: 'empty' });
              }}
            >
              Empty trash
            </Button>
          )}
        </div>
      </header>
      {failure !== undefined && <Alert>{failure}</Alert>}
      {isEmpty ? (
        <div className={styles.empty}>
          <span className={styles.emptyIcon} aria-hidden>
            <TrashIcon size={20} />
          </span>
          <p className={styles.emptyTitle}>The trash is empty</p>
          <p className={styles.emptyText}>
            Deleted columns, tasks and tags stay here for 30 days before they are deleted
            permanently.
          </p>
        </div>
      ) : (
        <>
          {trash.tags.length > 0 && (
            <section className={styles.tags} aria-labelledby="deleted-tags">
              <h2 id="deleted-tags" className={styles.tagsHeading}>
                <TagsIcon size={16} aria-hidden />
                Deleted tags <span className={styles.tagsCount}>{trash.tags.length}</span>
              </h2>
              <ul className={styles.tagList}>
                {trash.tags.map((tag) => (
                  <li key={tag.id} className={styles.deletedTag}>
                    <Tag name={tag.name} color={tag.color} isDeleted />
                    <span className={styles.tagInfo}>
                      <DeletionLine deletion={tag.deleted} now={now} />
                      <span>Used by {count(tag.taskCount, 'task')}</span>
                    </span>
                    <ItemButtons
                      name={`the tag ${tag.name}`}
                      onRestore={() => {
                        run(changes.restoreTag.mutateAsync(tag.id));
                      }}
                      onPurge={
                        canPurge
                          ? () => {
                              setPending({ kind: 'purgeTag', tag });
                            }
                          : undefined
                      }
                    />
                  </li>
                ))}
              </ul>
            </section>
          )}
          {isPhone && trash.columns.length > 0 && (
            <ColumnTabs
              columns={tabColumns}
              inView={inView ?? trash.columns[0]?.id}
              onSelect={(column) => {
                document.getElementById(columnElementId(column.id))?.scrollIntoView({
                  block: 'nearest',
                  inline: 'center',
                  behavior: prefersReducedMotion() ? 'auto' : 'smooth',
                });
              }}
            />
          )}
          {trash.columns.length > 0 && (
            <div className={clsx(boardStyles.board, styles.board)}>
              <div
                ref={scrollerRef}
                className={clsx(boardStyles.scroller, styles.scroller)}
                onScroll={() => {
                  if (isPhone) {
                    setInView(columnInView(scrollerRef.current, trash.columns));
                  }
                }}
              >
                {trash.columns.map((column) => (
                  <TrashColumnView
                    key={column.id}
                    column={column}
                    members={members}
                    now={now}
                    canPurge={canPurge}
                    onRestoreColumn={() => {
                      run(changes.restoreColumn.mutateAsync(column.id));
                    }}
                    onPurgeColumn={() => {
                      setPending({ kind: 'purgeColumn', column });
                    }}
                    onRestoreTask={(task) => {
                      restoreTask(task, column);
                    }}
                    onPurgeTask={(task) => {
                      setPending({ kind: 'purgeTask', task });
                    }}
                  />
                ))}
              </div>
            </div>
          )}
        </>
      )}
      <PurgeDialog
        pending={pending}
        totals={totals}
        isPending={
          changes.purgeTask.isPending ||
          changes.purgeColumn.isPending ||
          changes.purgeTag.isPending ||
          changes.empty.isPending
        }
        onClose={() => {
          setPending(undefined);
        }}
        onConfirm={(confirmed) => {
          switch (confirmed.kind) {
            case 'purgeTask':
              run(changes.purgeTask.mutateAsync(confirmed.task.key));
              break;
            case 'purgeColumn':
              run(changes.purgeColumn.mutateAsync(confirmed.column.id));
              break;
            case 'purgeTag':
              run(changes.purgeTag.mutateAsync(confirmed.tag.id));
              break;
            case 'empty':
              run(changes.empty.mutateAsync());
              break;
          }
        }}
      />
      {pending?.kind === 'restoreTask' && (
        <RestoreTaskDialog
          task={pending.task}
          column={pending.column}
          board={board}
          onClose={() => {
            setPending(undefined);
          }}
          onRestoreWithColumn={() => {
            const { task, column } = pending;
            run(
              changes.restoreColumn.mutateAsync(column.id).then(() =>
                // A task deleted together with its column comes back with it.
                task.deletedWithColumn
                  ? undefined
                  : changes.restoreTask.mutateAsync({ taskKey: task.key }),
              ),
            );
          }}
          onMoveTo={(columnId) => {
            run(changes.restoreTask.mutateAsync({ taskKey: pending.task.key, columnId }));
          }}
        />
      )}
    </div>
  );
}

/** How many items the trash holds, as its header and "Empty trash" count them. */
function totalsOf(trash: Trash) {
  return {
    tasks: trash.columns.reduce((sum, column) => sum + column.tasks.length, 0),
    columns: trash.columns.filter((column) => column.deleted !== null).length,
    tags: trash.tags.length,
  };
}

/** A column of the trash: one in the trash, tinted and outlined, or one on the board holding deleted tasks. */
function TrashColumnView({
  column,
  members,
  now,
  canPurge,
  onRestoreColumn,
  onPurgeColumn,
  onRestoreTask,
  onPurgeTask,
}: {
  column: TrashColumn;
  members: ReadonlyMap<string, BoardMember>;
  now: Date;
  canPurge: boolean;
  onRestoreColumn: () => void;
  onPurgeColumn: () => void;
  onRestoreTask: (task: TrashTask) => void;
  onPurgeTask: (task: TrashTask) => void;
}) {
  const deleted = column.deleted;
  return (
    <section
      id={columnElementId(column.id)}
      aria-label={deleted === null ? column.name : `${column.name}, deleted`}
      className={clsx(
        boardStyles.column,
        column.isDone && boardStyles.doneColumn,
        deleted !== null && styles.deletedColumn,
      )}
    >
      <div className={boardStyles.columnHeader}>
        {column.isDone ? (
          <CircleCheckIcon size={16} className={boardStyles.doneIcon} aria-hidden />
        ) : (
          <span className={clsx(boardStyles.dot, accentClass(column.color))} aria-hidden />
        )}
        <h2 className={boardStyles.columnName}>
          <bdi>{column.name}</bdi>
        </h2>
        <span className={boardStyles.count}>{column.tasks.length}</span>
      </div>
      {deleted !== null && (
        <div className={styles.columnDeletion}>
          <DeletionInfo deletion={deleted} now={now} />
          <ItemButtons
            name={`the column ${column.name}`}
            onRestore={onRestoreColumn}
            onPurge={canPurge ? onPurgeColumn : undefined}
          />
        </div>
      )}
      <ul className={clsx(boardStyles.cards, styles.cards)} aria-label={`Tasks of ${column.name}`}>
        {column.tasks.map((task) => (
          <li key={task.id}>
            <TrashCard
              task={task}
              isInDoneColumn={column.isDone}
              members={members}
              now={now}
              onRestore={() => {
                onRestoreTask(task);
              }}
              onPurge={
                canPurge
                  ? () => {
                      onPurgeTask(task);
                    }
                  : undefined
              }
            />
          </li>
        ))}
      </ul>
    </section>
  );
}

/**
 * A task in the trash: the board's card, not tinted, read-only, with its deletion below. Its tags
 * in the trash are struck through (requirements §8.8).
 */
function TrashCard({
  task,
  isInDoneColumn,
  members,
  now,
  onRestore,
  onPurge,
}: {
  task: TrashTask;
  isInDoneColumn: boolean;
  members: ReadonlyMap<string, BoardMember>;
  now: Date;
  onRestore: () => void;
  onPurge: (() => void) | undefined;
}) {
  const assignees = task.assignees
    .map((id) => members.get(id))
    .filter((member) => member !== undefined);
  const completedAt = isInDoneColumn ? task.completedAt : null;
  const showsDueDate = !isInDoneColumn && task.dueAt != null;
  return (
    <article
      aria-label={`${task.key}: ${task.title}`}
      className={clsx(cardStyles.card, styles.card)}
    >
      <div className={cardStyles.top}>
        <span className={cardStyles.identity}>
          <PriorityIcon priority={task.priority} />
          <span className={cardStyles.key}>{task.key}</span>
        </span>
        {completedAt != null ? (
          <span className={clsx(cardStyles.stamp, cardStyles.completed)}>
            <CircleCheckIcon size={12} aria-hidden />
            Completed {timeAgo(completedAt, now)}
          </span>
        ) : (
          <span className={cardStyles.stamp}>Edited {timeAgo(task.updatedAt, now)}</span>
        )}
      </div>
      <div className={cardStyles.body}>
        <p className={cardStyles.title}>
          <bdi>{task.title}</bdi>
        </p>
        {!isInDoneColumn && task.descriptionPreview !== '' && (
          <p className={cardStyles.preview}>{task.descriptionPreview}</p>
        )}
        {task.tags.length > 0 && (
          <TagList tags={task.tags.map((tag) => ({ ...tag, isDeleted: tag.inTrash }))} />
        )}
        {(showsDueDate || assignees.length > 0) && (
          <div className={cardStyles.footer}>
            {showsDueDate && task.dueAt != null && (
              <DueDate dueAt={task.dueAt} now={now} isCompleted={false} />
            )}
            {assignees.length > 0 && (
              <span className={cardStyles.assignees}>
                <AvatarStack users={assignees} max={3} />
              </span>
            )}
          </div>
        )}
        <div className={styles.cardDeletion}>
          <DeletionInfo deletion={task.deleted} now={now} withColumn={task.deletedWithColumn} />
          <ItemButtons name={task.key} onRestore={onRestore} onPurge={onPurge} />
        </div>
      </div>
    </article>
  );
}

/**
 * The "Deleted" label with who deleted the item, when, and the days until it is deleted
 * permanently (requirements §8.8). Color is never the only sign: the label says it.
 */
function DeletionInfo({
  deletion,
  now,
  withColumn = false,
}: {
  deletion: Deletion;
  now: Date;
  withColumn?: boolean;
}) {
  return (
    <span className={styles.deletion}>
      <span className={styles.deletedLabel}>
        <TrashIcon size={14} aria-hidden />
        Deleted
      </span>
      <DeletionLine deletion={deletion} now={now} withColumn={withColumn} />
    </span>
  );
}

/** "Ana Lindqvist · Dec 6", then "25 days left". */
function DeletionLine({
  deletion,
  now,
  withColumn = false,
}: {
  deletion: Deletion;
  now: Date;
  withColumn?: boolean;
}) {
  const regional = useRegionalSettings();
  const day = formatDay(wallClockOf(deletion.at), regional.dateFormat, false);
  return (
    <>
      <span>
        {withColumn ? 'With the column' : <bdi>{deletion.by.displayName}</bdi>} · {day}
      </span>
      <span>{daysLeft(deletion.purgeAt, now)}</span>
    </>
  );
}

/** "28 days left", counting a part of a day as a day, as the purge runs hourly. */
export function daysLeft(purgeAt: string, now: Date): string {
  const days = Math.max(0, Math.ceil((new Date(purgeAt).getTime() - now.getTime()) / 86_400_000));
  return days === 0 ? 'Deleted within the hour' : `${count(days, 'day')} left`;
}

/** An item's restore button and, with PurgeTrash, its permanent delete button. */
function ItemButtons({
  name,
  onRestore,
  onPurge,
}: {
  name: string;
  onRestore: () => void;
  onPurge: (() => void) | undefined;
}) {
  return (
    <span className={styles.itemButtons}>
      <IconButton aria-label={`Restore ${name}`} onPress={onRestore}>
        <RestoreIcon size={16} />
      </IconButton>
      {onPurge !== undefined && (
        <IconButton aria-label={`Delete ${name} permanently`} onPress={onPurge}>
          <TrashIcon size={16} />
        </IconButton>
      )}
    </span>
  );
}

/** The confirmations of permanent deletion (requirements §8.11), each saying what goes. */
function PurgeDialog({
  pending,
  totals,
  isPending,
  onClose,
  onConfirm,
}: {
  pending: Pending | undefined;
  totals: ReturnType<typeof totalsOf>;
  isPending: boolean;
  onClose: () => void;
  onConfirm: (pending: Exclude<Pending, { kind: 'restoreTask' }>) => void;
}) {
  const confirming = pending?.kind === 'restoreTask' ? undefined : pending;
  const text = confirming === undefined ? undefined : purgeText(confirming, totals);
  return (
    <Dialog
      title={text?.title ?? ''}
      isOpen={confirming !== undefined}
      onClose={onClose}
      phoneSheet="bottom"
      footer={
        <DialogButtons>
          <Button variant="secondary" onPress={onClose}>
            Cancel
          </Button>
          <Button
            variant="danger"
            isDisabled={isPending}
            onPress={() => {
              if (confirming !== undefined) {
                onConfirm(confirming);
              }
            }}
          >
            {text?.confirm}
          </Button>
        </DialogButtons>
      }
    >
      <p className={boardStyles.dialogText}>{text?.body} This can’t be undone.</p>
    </Dialog>
  );
}

function purgeText(
  pending: Exclude<Pending, { kind: 'restoreTask' }>,
  totals: ReturnType<typeof totalsOf>,
): { title: string; body: string; confirm: string } {
  switch (pending.kind) {
    case 'purgeTask':
      return {
        title: `Delete ${pending.task.key} permanently?`,
        body: `“${pending.task.title}” will be deleted permanently.`,
        confirm: 'Delete permanently',
      };
    case 'purgeColumn':
      return {
        title: `Delete “${pending.column.name}” permanently?`,
        body: `The column and its ${count(pending.column.tasks.length, 'task')} will be deleted permanently.`,
        confirm: 'Delete permanently',
      };
    case 'purgeTag':
      return {
        title: `Delete the tag “${pending.tag.name}” permanently?`,
        body: `It will be removed from ${count(pending.tag.taskCount, 'task')} and deleted permanently.`,
        confirm: 'Delete permanently',
      };
    case 'empty':
      return {
        title: 'Empty the trash?',
        body: `${listOf([
          count(totals.tasks, 'task'),
          count(totals.columns, 'column'),
          count(totals.tags, 'tag'),
        ])} will be deleted permanently.`,
        confirm: 'Empty trash',
      };
  }
}

/** "4 tasks, 1 column and 2 tags". */
function listOf(items: readonly string[]): string {
  return items.length < 2
    ? (items[0] ?? '')
    : `${items.slice(0, -1).join(', ')} and ${items.at(-1) ?? ''}`;
}

/**
 * Restoring a task whose column is in the trash too (requirements §8.8): restore the column with
 * it, or move the task to a column on the board, chosen in a second step.
 */
function RestoreTaskDialog({
  task,
  column,
  board,
  onClose,
  onRestoreWithColumn,
  onMoveTo,
}: {
  task: TrashTask;
  column: TrashColumn;
  board: Board;
  onClose: () => void;
  onRestoreWithColumn: () => void;
  onMoveTo: (columnId: string) => void;
}) {
  const columns = inBoardOrder(board.columns);
  const [choosing, setChoosing] = useState(false);
  const [target, setTarget] = useState(columns[0]?.id ?? '');
  return (
    <Dialog
      title={`Restore ${task.key}?`}
      isOpen
      onClose={onClose}
      phoneSheet="bottom"
      footer={
        <DialogButtons>
          <Button variant="secondary" onPress={onClose}>
            Cancel
          </Button>
          {choosing ? (
            <Button
              isDisabled={target === ''}
              onPress={() => {
                onMoveTo(target);
              }}
            >
              Restore to this column
            </Button>
          ) : (
            <>
              <Button
                variant="secondary"
                onPress={() => {
                  setChoosing(true);
                }}
              >
                Move to a column
              </Button>
              <Button onPress={onRestoreWithColumn}>Restore with column</Button>
            </>
          )}
        </DialogButtons>
      }
    >
      <p className={boardStyles.dialogText}>
        Its column, <bdi>{column.name}</bdi>, is in the trash too. Restore the column with it, or
        move the task to a column on the board.
      </p>
      {choosing && (
        <Select
          label="Column"
          options={columns.map((option) => ({ id: option.id, label: option.name }))}
          value={target}
          onChange={setTarget}
        />
      )}
    </Dialog>
  );
}
