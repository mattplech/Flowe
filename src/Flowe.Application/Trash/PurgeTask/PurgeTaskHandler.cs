// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Tasks;
using Flowe.Domain.Projects;

namespace Flowe.Application.Trash.PurgeTask;

internal sealed class PurgeTaskHandler(
    ProjectAccessContext projectAccess,
    ITaskRepository tasks,
    IUnitOfWork unitOfWork) : ICommandHandler<PurgeTask, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.PurgeTrash, OperationCategory.DestructiveAdministrative);

    public async Task<Result<Unit>> HandleAsync(PurgeTask command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        var found = await tasks.GetForPurgeAsync(access.ProjectId, TaskLocator.Parse(command.TaskKeyOrId), cancellationToken);

        // A task the user can't see in the trash is reported like one that isn't there (requirements §8.8).
        if (found is not { } purge || !TrashRules.CanSeeTask(access, purge.ColumnInTrash))
        {
            return Errors.TaskNotFound;
        }

        purge.Task.Purge(TaskKeys.Of(access, purge.Task));
        tasks.Remove(purge.Task);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
