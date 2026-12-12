// SPDX-License-Identifier: AGPL-3.0-or-later

import { createFileRoute } from '@tanstack/react-router';
import { BoardErrorPage, loadTrashPage, TrashPage } from '../../../features/board';

/** A project's trash, an alternative view of its board (requirements §8.8). */
export const Route = createFileRoute('/_app/p/$key_/trash')({
  loader: ({ context, params }) => loadTrashPage(context.queryClient, params.key),
  component: function TrashRoute() {
    return <TrashPage projectKey={Route.useParams().key} />;
  },
  errorComponent: ({ error }) => <BoardErrorPage error={error} />,
});
