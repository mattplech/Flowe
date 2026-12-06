// SPDX-License-Identifier: AGPL-3.0-or-later

import type { QueryClient } from '@tanstack/react-query';
import { useQueryClient, useSuspenseQuery } from '@tanstack/react-query';
import { useState } from 'react';
import { ApiError } from '../../shared/api';
import { boardQuery, useAddColumn, useDeleteColumn, useMoveColumn, useUpdateColumn } from './api';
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
 */
export function BoardPage({ projectKey }: { projectKey: string }) {
  const queryClient = useQueryClient();
  const board = useSuspenseQuery(boardQuery(projectKey)).data;
  const key = board.project.key;
  const [now] = useState(() => new Date());
  const [notice, setNotice] = useState<BoardNotice>();
  const [revealColumnId, setRevealColumnId] = useState<string>();

  const addColumn = useAddColumn(key);
  const updateColumn = useUpdateColumn(key);
  const moveColumn = useMoveColumn(key);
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

  return (
    <BoardView
      board={board}
      now={now}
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
          setNotice(undefined);
          const open = board.columns.filter((other) => !other.isDone);
          const index = open.findIndex((other) => other.id === column.id);
          const move =
            direction === 'left'
              ? { columnId: column.id, before: open[index - 1]?.id }
              : { columnId: column.id, after: open[index + 1]?.id };
          moveColumn.mutate(move, {
            onError: (error) => {
              setNotice({
                message: `“${column.name}” couldn’t be moved: ${error instanceof ApiError ? error.message : 'Flowe can’t be reached.'}`,
              });
            },
          });
        },
      }}
      revealColumnId={revealColumnId}
    />
  );
}
