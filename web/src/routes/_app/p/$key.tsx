// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { BoardErrorPage, BoardPage, loadBoardPage } from '../../../features/board';

interface BoardSearch {
  /** The task open in the task detail dialog, by its task key (requirements §8.3). */
  task?: string;
}

export const Route = createFileRoute('/_app/p/$key')({
  validateSearch: (search: Record<string, unknown>): BoardSearch =>
    typeof search.task === 'string' && search.task !== '' ? { task: search.task } : {},
  loader: ({ context, params }) => loadBoardPage(context.queryClient, params.key),
  component: function BoardRoute() {
    return <BoardPage projectKey={Route.useParams().key} taskKey={Route.useSearch().task} />;
  },
  errorComponent: ({ error }) => <BoardErrorPage error={error} />,
});
