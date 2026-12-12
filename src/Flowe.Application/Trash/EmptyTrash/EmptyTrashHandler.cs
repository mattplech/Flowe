// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Trash.EmptyTrash;

internal sealed class EmptyTrashHandler(
    ProjectAccessContext projectAccess,
    ITrashRepository trash,
    IUnitOfWork unitOfWork) : ICommandHandler<EmptyTrash, TrashPurge>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.PurgeTrash, OperationCategory.DestructiveAdministrative);

    public async Task<Result<TrashPurge>> HandleAsync(EmptyTrash command, CancellationToken cancellationToken)
    {
        // Only what the user sees in the trash goes (requirements §8.8).
        var access = projectAccess.Access;
        var visibility = TrashRules.VisibilityOf(access);
        if (!visibility.Any)
        {
            return new TrashPurge(0, 0, 0);
        }

        var purged = await trash.PurgeAsync(
            new TrashSelection(
                access.ProjectId,
                DeletedBefore: null,
                visibility.Tasks,
                TasksInDeletedColumns: false,
                visibility.Columns,
                visibility.Tags),
            cancellationToken);
        TrashPurges.Record(unitOfWork, purged);
        await unitOfWork.CommitAsync(cancellationToken);
        return TrashPurges.Count(purged);
    }
}
