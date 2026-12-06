// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { BoardErrorPage, BoardPage, loadBoardPage } from '../../../features/board';

export const Route = createFileRoute('/_app/p/$key')({
  loader: ({ context, params }) => loadBoardPage(context.queryClient, params.key),
  component: function BoardRoute() {
    return <BoardPage projectKey={Route.useParams().key} />;
  },
  errorComponent: ({ error }) => <BoardErrorPage error={error} />,
});
