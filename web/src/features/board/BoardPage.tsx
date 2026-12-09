// SPDX-License-Identifier: AGPL-3.0-or-later

import type { QueryClient } from '@tanstack/react-query';
import { useQueryClient, useSuspenseQuery } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useEffect, useState } from 'react';
import { ApiError } from '../../shared/api';
import { UndoPopups } from '../../shared/ui';
import { sessionQuery } from '../auth';
import { LeaveProjectDialog, MembersDialog } from '../projects';
import { CreateTaskDialog, summaryOf, TaskDetailDialog } from '../task-detail';
import {
  boardQuery,
  useAddColumn,
  useBoardCache,
  useDeleteColumn,
  useMoveColumn,
  useMoveTask,
  useUpdateColumn,
  withoutTask,
  withTask,
  type BoardColumn,
} from './api';
import { BoardView, type BoardNotice } from './BoardView';

/** Loads the board before the page opens; a cached board is shown at once and refreshed. */
export async function loadBoardPage(queryClient: QueryClient, projectKey: string) {
  await queryClient.query({ ...boardQuery(projectKey), staleTime: 'static' });
}

/**
 * A project's board, at `/p/{key}` (requirements §8.1), with its columns and what the user may do
 * with them (requirements §8.2). Edits made on a column someone else changed meanwhile are refused;
 * until conflicts can be resolved (step 5), the page says so and offers Reload (architecture:
 * Delivery plan).
 *
 * The task in the address, `?task=WEB-42`, opens over the board in the task detail dialog; a
 * column's "New task" opens the create-task dialog (requirements §8.3). Both put the task they
 * changed into the board's cached data.
 *
 * The header's members and "Invite" open the Members dialog, and the options menu offers "Leave
 * project" to every member but the Owner (requirements §7.4). Removals the user can still undo,
 * such as unassigning someone, show their popups here and are sent when the board is left (ADR 0041).
 */
export function BoardPage({
  projectKey,
  taskKey,
}: {
  projectKey: string;
  taskKey?: string | undefined;
}) {
  const queryClient = useQueryClient();
  const navigate = useNavigate({ from: '/p/$key' });
  const board = useSuspenseQuery(boardQuery(projectKey)).data;
  const userId = useSuspenseQuery(sessionQuery).data.user.id;
  const key = board.project.key;
  const cache = useBoardCache(key);
  const now = useMinuteClock();
  const [notice, setNotice] = useState<BoardNotice>();
  const [revealColumnId, setRevealColumnId] = useState<string>();
  const [creatingIn, setCreatingIn] = useState<BoardColumn>();
  const [members, setMembers] = useState<{ invite: boolean }>();
  const [leaving, setLeaving] = useState(false);
  const isOwner = board.members.some((member) => member.id === userId && member.role === 'owner');

  const addColumn = useAddColumn(key);
  const updateColumn = useUpdateColumn(key);
  const moveColumn = useMoveColumn(key);
  const moveTask = useMoveTask(key);
  const deleteColumn = useDeleteColumn(key);

  const reload = () => {
    setNotice(undefined);
    void queryClient.invalidateQueries({ queryKey: boardQuery(key).queryKey });
  };

  /** Explains a refused change; Reload is offered when the board no longer matches the server. */
  const report = (error: unknown) => {
    if (!(error instanceof ApiError)) {
      setNotice({ message: 'Flowe can’t be reached. Check your connection and try again.' });
    } else if (error.code === 'concurrency.conflict') {
      setNotice({
        message: 'Someone else changed this column in the meantime. Reload to see their change.',
        onReload: reload,
      });
    } else if (error.code === 'column.not_found') {
      setNotice({ message: 'This column has been deleted in the meantime.', onReload: reload });
    } else {
      setNotice({ message: error.message });
    }
  };

  /** Moves a column next to another; it shows at once and is rolled back if refused (§8.5). */
  const moveColumnTo = (
    column: BoardColumn,
    { after, before }: { after: string | undefined; before: string | undefined },
  ) => {
    setNotice(undefined);
    moveColumn.mutate(
      { columnId: column.id, after, before },
      {
        onError: (error) => {
          setNotice({
            message: `“${column.name}” couldn’t be moved: ${error instanceof ApiError ? error.message : 'Flowe can’t be reached.'}`,
          });
        },
      },
    );
  };

  const closeTask = () => {
    void navigate({ search: {} });
  };

  return (
    <>
      <BoardView
        board={board}
        now={now}
        onOpenMembers={(invite) => {
          setMembers({ invite });
        }}
        onLeave={
          isOwner
            ? undefined
            : () => {
                setLeaving(true);
              }
        }
        notice={notice}
        onDismissNotice={() => {
          setNotice(undefined);
        }}
        isAddingColumn={addColumn.isPending}
        onAddColumn={() => {
          setNotice(undefined);
          addColumn.mutate(undefined, {
            onSuccess: (column) => {
              setRevealColumnId(column.id);
            },
            onError: report,
          });
        }}
        onDeleteColumn={(column) => {
          setNotice(undefined);
          deleteColumn.mutate(column.id, { onError: report });
        }}
        columnActions={{
          onRename: async (column, name) => {
            setNotice(undefined);
            try {
              await updateColumn.mutateAsync({
                columnId: column.id,
                changes: { name, version: column.version },
              });
              return undefined;
            } catch (error) {
              // A name that is taken or invalid is explained at the field, which stays open.
              if (
                error instanceof ApiError &&
                (error.code === 'column.name_taken' || error.code === 'validation.failed')
              ) {
                return error.fieldErrors.name?.[0] ?? error.message;
              }
              report(error);
              return undefined;
            }
          },
          onRecolor: (column, color) => {
            setNotice(undefined);
            updateColumn.mutate(
              { columnId: column.id, changes: { color, version: column.version } },
              { onError: report },
            );
          },
          onMove: (column, direction) => {
            const open = board.columns.filter((other) => !other.isDone);
            const index = open.findIndex((other) => other.id === column.id);
            moveColumnTo(
              column,
              direction === 'left'
                ? { after: undefined, before: open[index - 1]?.id }
                : { after: open[index + 1]?.id, before: undefined },
            );
          },
        }}
        onMoveColumn={moveColumnTo}
        onMoveTask={(move) => {
          setNotice(undefined);
          moveTask(move, (error, task) => {
            if (
              error instanceof ApiError &&
              (error.code === 'column.not_found' || error.code === 'task.not_found')
            ) {
              setNotice({
                message: `${task.key} couldn’t be moved: ${error.message}`,
                onReload: reload,
              });
            } else {
              setNotice({
                message: `${task.key} couldn’t be moved: ${error instanceof ApiError ? error.message : 'Flowe can’t be reached.'}`,
              });
            }
          });
        }}
        revealColumnId={revealColumnId}
        onNewTask={setCreatingIn}
        onOpenTask={(task) => {
          void navigate({ search: { task: task.key } });
        }}
      />
      {members !== undefined && (
        <MembersDialog
          project={board.project}
          currentUserId={userId}
          canManage={board.permissions.includes('manageMembers')}
          startWithInvite={members.invite}
          onClose={() => {
            setMembers(undefined);
          }}
          onChanged={() => void cache.refresh()}
        />
      )}
      {leaving && (
        <LeaveProjectDialog
          project={board.project}
          onClose={() => {
            setLeaving(false);
          }}
          onLeft={() => {
            // The board goes from the cache once the page has left it, so it isn't loaded again.
            void navigate({ to: '/' }).then(() => {
              queryClient.removeQueries({ queryKey: boardQuery(key).queryKey });
            });
          }}
        />
      )}
      <UndoPopups />
      {creatingIn !== undefined && (
        <CreateTaskDialog
          projectKey={key}
          column={creatingIn}
          members={board.members}
          onClose={() => {
            setCreatingIn(undefined);
          }}
          onCreated={(task) => {
            cache.update((current) => withTask(current, summaryOf(task)));
            setCreatingIn(undefined);
          }}
        />
      )}
      {taskKey !== undefined && (
        <TaskDetailDialog
          key={taskKey.toUpperCase()}
          taskKey={taskKey}
          columns={board.columns}
          members={board.members}
          canEdit={board.permissions.includes('updateTask')}
          canDelete={board.permissions.includes('deleteTask')}
          now={now}
          onClose={closeTask}
          onChanged={(task) => {
            cache.update((current) => withTask(current, summaryOf(task)));
          }}
          onDeleted={(task) => {
            cache.update((current) => withoutTask(current, task.id));
            closeTask();
          }}
        />
      )}
    </>
  );
}

/** The current time, renewed every minute, so "Edited 5 minutes ago" and due dates stay current. */
function useMinuteClock(): Date {
  const [now, setNow] = useState(() => new Date());
  useEffect(() => {
    const timer = setInterval(() => {
      setNow(new Date());
    }, 60_000);
    return () => {
      clearInterval(timer);
    };
  }, []);
  return now;
}
