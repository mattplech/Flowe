// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import {
  BoardErrorPage,
  BoardPage,
  loadBoardPage,
  validateBoardSearch,
} from '../../../features/board';

export const Route = createFileRoute('/_app/p/$key')({
  validateSearch: validateBoardSearch,
  loader: ({ context, params }) => loadBoardPage(context.queryClient, params.key),
  component: function BoardRoute() {
    const search = Route.useSearch();
    return (
      <BoardPage
        projectKey={Route.useParams().key}
        taskKey={search.task}
        details={search.details !== undefined}
        settings={search.settings !== undefined}
        activity={search.activity !== undefined}
      />
    );
  },
  errorComponent: ({ error }) => <BoardErrorPage error={error} />,
});
