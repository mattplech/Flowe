// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Common;

namespace Flowe.Application.Trash.PurgeExpiredTrash;

internal sealed class PurgeExpiredTrashHandler(
    ITrashRepository trash,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<PurgeExpiredTrash, TrashPurge>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.Internal();

    public async Task<Result<TrashPurge>> HandleAsync(PurgeExpiredTrash command, CancellationToken cancellationToken)
    {
        // Each item counts from its own deletion: a task deleted on its own before its column goes
        // when its own 30 days are up, and every task in a column goes with it.
        var purged = await trash.PurgeAsync(
            new TrashSelection(
                ProjectId: null,
                TrashRetention.Cutoff(timeProvider.GetUtcNow()),
                Tasks: true,
                TasksInDeletedColumns: true,
                Columns: true,
                Tags: true),
            cancellationToken);
        TrashPurges.Record(unitOfWork, purged);
        await unitOfWork.CommitAsync(cancellationToken);
        return TrashPurges.Count(purged);
    }
}
