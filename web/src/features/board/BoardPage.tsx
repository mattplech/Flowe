// SPDX-License-Identifier: AGPL-3.0-or-later

import type { QueryClient } from '@tanstack/react-query';
import { useQuery, useQueryClient, useSuspenseQuery } from '@tanstack/react-query';
import { useNavigate } from '@tanstack/react-router';
import { useEffect, useEffectEvent, useState } from 'react';
import { ApiError, conflictOf, itemInTrashOf } from '../../shared/api';
import { offerUndo } from '../../shared/lib';
import { ConflictColor, UndoPopups, type ConflictChange } from '../../shared/ui';
import { sessionQuery } from '../auth';
import {
  canOpenSettings,
  LeaveProjectDialog,
  MembersDialog,
  ProjectDetailsDialog,
  ProjectSettingsDialog,
  useRecordProjectOpened,
  useSetFavorite,
} from '../projects';
import { ActivityDialog } from '../activity';
import { CreateTaskDialog, summaryOf, TaskDetailDialog } from '../task-detail';
import {
  boardQuery,
  restoreColumn,
  restoreTask,
  useAddColumn,
  useBoardCache,
  useDeleteColumn,
  useMoveColumn,
  useMoveTask,
  useSetSortMode,
  useUpdateColumn,
  withFavorite,
  withoutTask,
  withTag,
  withTask,
  type BoardColumn,
  type ColumnChanges,
} from './api';
import { BoardView, type BoardNotice } from './BoardView';
import { useMinuteClock } from './useMinuteClock';
import { canSeeTrash, trashQuery } from './trashApi';

/** Loads the board before the page opens; a cached board is shown at once and refreshed. */
export async function loadBoardPage(queryClient: QueryClient, projectKey: string) {
  await queryClient.query({ ...boardQuery(projectKey), staleTime: 'static' });
}

/**
 * A project's board, at `/p/{key}` (requirements §8.1), with its columns and what the user may do
 * with them (requirements §8.2). An edit of a column someone else changed meanwhile is refused; the
 * page lists their changes and offers Reload, or Overwrite, which sends the edit again with the
 * column's version now (requirements §9.1).
 *
 * The task in the address, `?task=WEB-42`, opens over the board in the task detail dialog; a
 * column's "New task" opens the create-task dialog (requirements §8.3). Both put the task they
 * changed into the board's cached data.
 *
 * The header's members and "Invite" open the Members dialog, and the options menu offers "Leave
 * project" to every member but the Owner (requirements §7.4). The project's icon and name, and
 * "Project details" in the options menu, open Project details at `?details`; "Project settings"
 * opens the settings at `?settings`, for users who may open them (requirements §7.1). "Activity"
 * opens the project's activity log at `?activity`, for users with ViewActivityLog (requirements
 * §10.1); a task key in it opens the task, and Back returns to the log. For members,
 * the star beside the name marks the project as a favorite, and opening the board is recorded for
 * the home page's recent projects (requirements §13.8). Deleting the
 * project, or leaving it, returns to the home page. Removals the user can still undo,
 * such as unassigning someone, show their popups here and are sent when the board is left (ADR 0041).
 *
 * Deleting a task or a column moves it to the trash, and its "Undo" popup restores it (requirements
 * §8.8). The header's Trash button, for users who see anything there, opens `/p/{key}/trash`.
 */
export function BoardPage({
  projectKey,
  taskKey,
  details = false,
  settings = false,
  activity = false,
}: {
  projectKey: string;
  taskKey?: string | undefined;
  /** Project details are open, at `?details`. */
  details?: boolean;
  /** The project settings are open, at `?settings`; only for users who may open them. */
  settings?: boolean;
  /** The activity log is open, at `?activity`; only for users who may read it. */
  activity?: boolean;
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
  // Favorites and recent projects are a member's. A Super Admin who views a project they aren't
  // a member of (step 8) gets neither: no star, and no opening recorded.
  const isMember = board.members.some((member) => member.id === userId);
  const mayOpenSettings = canOpenSettings(board.permissions);
  const mayReadActivity = board.permissions.includes('viewActivityLog');
  const mayManageTags = board.permissions.includes('manageTags');
  // The task dialogs' tag pickers offer to restore a tag in the trash rather than create one with
  // its name (requirements §8.6); only users with ManageTags see tags there. Loading the trash
  // counts as a board load, so it is loaded only once a picker's search names no tag, and then
  // kept for a while; changes to the tags in the settings load it again. A stale name only changes
  // the offer: creating a tag with a name in the trash restores that tag anyway.
  const [needsTagsInTrash, setNeedsTagsInTrash] = useState(false);
  const trash = useQuery({
    ...trashQuery(key),
    enabled: mayManageTags && needsTagsInTrash,
    staleTime: 5 * 60_000,
  });
  const needTagsInTrash = () => {
    setNeedsTagsInTrash(true);
  };

  /** Leaves the board for the home page; the board goes from the cache once the page has left it. */
  const leaveBoard = () => {
    void navigate({ to: '/' }).then(() => {
      queryClient.removeQueries({ queryKey: boardQuery(key).queryKey });
    });
  };
  const openDetails = () => {
    void navigate({ search: { details: '' } });
  };
  const openSettings = () => {
    void navigate({ search: { settings: '' } });
  };
  const openActivity = () => {
    void navigate({ search: { activity: '' } });
  };
  const openTrash = () => {
    void navigate({ to: '/p/$key/trash', params: { key } });
  };

  const addColumn = useAddColumn(key);
  const updateColumn = useUpdateColumn(key);
  const moveColumn = useMoveColumn(key);
  const moveTask = useMoveTask(key);
  const deleteColumn = useDeleteColumn(key);
  const setSortMode = useSetSortMode(key);
  const setFavorite = useSetFavorite();
  const recordOpened = useRecordProjectOpened();

  // Each time the board of a project opens, for "Pick up where you left off" (§13.8).
  const onOpened = useEffectEvent(() => {
    if (isMember) {
      recordOpened(key);
    }
  });
  useEffect(() => {
    onOpened();
  }, [key]);

  const reload = () => {
    setNotice(undefined);
    void queryClient.invalidateQueries({ queryKey: boardQuery(key).queryKey });
  };

  /** Explains a refused change; Reload is offered when the board no longer matches the server. */
  const report = (error: unknown) => {
    if (!(error instanceof ApiError)) {
      setNotice({ message: 'Flowe can’t be reached. Check your connection and try again.' });
    } else if (error.code === 'column.not_found' || error.code === 'task.not_found') {
      setNotice({ message: 'This column has been deleted in the meantime.', onReload: reload });
    } else {
      setNotice({ message: error.message });
    }
  };

  /**
   * Renames or recolors a column, sent with the version of `column`, the column as the user saw it.
   * A conflict lists the other change; Overwrite sends the same edit with the version it has now.
   */
  const editColumn = (column: BoardColumn, edit: Omit<ColumnChanges, 'version'>) =>
    updateColumn
      .mutateAsync({ columnId: column.id, changes: { ...edit, version: column.version } })
      .then(
        () => undefined,
        (error: unknown) => {
          const current = conflictOf(error) as BoardColumn | undefined;
          if (current === undefined) {
            throw error;
          }
          setNotice({
            conflict: {
              subject: `the column “${column.name}”`,
              changes: columnConflictChanges(column, current),
              onReload: reload,
              onOverwrite: () => {
                setNotice(undefined);
                void editColumn({ ...column, version: current.version }, edit).catch(report);
              },
            },
          });
          return undefined;
        },
      );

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

  /** Closes whatever the address opened over the board: a task, Project details, the settings or the log. */
  const closeDialog = () => {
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
        onOpenDetails={openDetails}
        onOpenSettings={mayOpenSettings ? openSettings : undefined}
        onOpenActivity={mayReadActivity ? openActivity : undefined}
        onOpenTrash={canSeeTrash(board.permissions) ? openTrash : undefined}
        onFavoriteChange={
          isMember
            ? (favorite) => {
                cache.update((current) => withFavorite(current, favorite));
                setFavorite(key, favorite, () => {
                  cache.update((current) => withFavorite(current, !favorite));
                });
              }
            : undefined
        }
        onSortModeChange={(column, mode) => {
          setNotice(undefined);
          setSortMode(column.id, mode, (error) => {
            setNotice({
              message: `“${column.name}” couldn’t be sorted: ${error instanceof ApiError ? error.message : 'Flowe can’t be reached.'}`,
            });
          });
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
          deleteColumn.mutate(column.id, {
            onSuccess: () => {
              offerUndo({
                message: `“${column.name}” moved to the trash`,
                undo: () => {
                  restoreColumn(key, column.id).then(() => void cache.refresh(), report);
                },
              });
            },
            onError: report,
          });
        }}
        columnActions={{
          onRename: async (column, name) => {
            setNotice(undefined);
            try {
              await editColumn(column, { name });
              return undefined;
            } catch (error) {
              // A name in the trash closes the field: the board offers to restore that column (§8.2).
              const trashed = itemInTrashOf(error);
              if (trashed !== undefined) {
                setNotice({
                  message: `A column named “${trashed.name}” is in the trash.`,
                  action: {
                    label: 'Restore it',
                    onPress: () => {
                      setNotice(undefined);
                      restoreColumn(key, trashed.id).then(() => void cache.refresh(), report);
                    },
                  },
                });
                return undefined;
              }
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
            void editColumn(column, { color }).catch(report);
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
          onLeft={leaveBoard}
        />
      )}
      {details && (
        <ProjectDetailsDialog
          project={board.project}
          onClose={closeDialog}
          onOpenSettings={mayOpenSettings ? openSettings : undefined}
          onOpenMembers={() => {
            closeDialog();
            setMembers({ invite: false });
          }}
        />
      )}
      {settings && mayOpenSettings && (
        <ProjectSettingsDialog
          project={board.project}
          currentUserId={userId}
          onClose={closeDialog}
          onSaved={() => {
            void cache.refresh();
            openDetails();
          }}
          onOwnershipTransferred={() => {
            closeDialog();
            void cache.refresh();
          }}
          onDeleted={leaveBoard}
          onTaskTagsChanged={() => {
            void cache.refresh();
            void queryClient.invalidateQueries({ queryKey: trashQuery(key).queryKey });
          }}
        />
      )}
      {activity && mayReadActivity && (
        <ActivityDialog
          project={board.project}
          members={board.members}
          now={now}
          onClose={closeDialog}
        />
      )}
      <UndoPopups />
      {creatingIn !== undefined && (
        <CreateTaskDialog
          projectKey={key}
          column={creatingIn}
          members={board.members}
          projectTags={board.tags}
          tagsInTrash={trash.data?.tags}
          onNeedTagsInTrash={needTagsInTrash}
          canManageTags={mayManageTags}
          onClose={() => {
            setCreatingIn(undefined);
          }}
          onCreated={(task) => {
            cache.update((current) => withTask(current, summaryOf(task)));
            setCreatingIn(undefined);
          }}
          onTagCreated={(tag) => {
            cache.update((current) => withTag(current, tag));
          }}
        />
      )}
      {taskKey !== undefined && (
        <TaskDetailDialog
          key={taskKey.toUpperCase()}
          taskKey={taskKey}
          columns={board.columns}
          projectKey={key}
          members={board.members}
          projectTags={board.tags}
          canEdit={board.permissions.includes('updateTask')}
          tagsInTrash={trash.data?.tags}
          onNeedTagsInTrash={needTagsInTrash}
          canManageTags={mayManageTags}
          canDelete={board.permissions.includes('deleteTask')}
          canViewHistory={mayReadActivity}
          now={now}
          onClose={closeDialog}
          onChanged={(task) => {
            cache.update((current) => withTask(current, summaryOf(task)));
          }}
          onDeleted={(task) => {
            cache.update((current) => withoutTask(current, task.id));
            closeDialog();
            offerUndo({
              message: `${task.key} moved to the trash`,
              undo: () => {
                restoreTask(task.key).then((restored) => {
                  cache.update((current) => withTask(current, restored));
                }, report);
              },
            });
          }}
          onTagCreated={(tag) => {
            cache.update((current) => withTag(current, tag));
          }}
        />
      )}
    </>
  );
}

/** The column's fields that someone else changed since the user saw it (requirements §9.1). */
function columnConflictChanges(seen: BoardColumn, current: BoardColumn): ConflictChange[] {
  const changes: ConflictChange[] = [];
  if (current.name !== seen.name) {
    changes.push({ label: 'Name', value: <bdi>{current.name}</bdi> });
  }
  if (current.color !== seen.color) {
    changes.push({ label: 'Color', value: <ConflictColor color={current.color} /> });
  }
  return changes;
}
