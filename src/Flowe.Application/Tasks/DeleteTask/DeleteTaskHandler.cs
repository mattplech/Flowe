// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tasks.DeleteTask;

internal sealed class DeleteTaskHandler(
    ProjectAccessContext projectAccess,
    ITaskRepository tasks,
    IUnitOfWork unitOfWork) : ICommandHandler<DeleteTask, Unit>, IHasPolicy
{
    /// <summary>Destructive until the trash makes deleting reversible (architecture: Operation categories).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.DeleteTask, OperationCategory.DestructiveAdministrative);

    public async Task<Result<Unit>> HandleAsync(DeleteTask command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        if (await tasks.GetForDeleteAsync(access.ProjectId, TaskLocator.Parse(command.TaskKeyOrId), cancellationToken) is not { } task)
        {
            return Errors.TaskNotFound;
        }

        task.Delete(TaskKeys.Of(access, task));
        tasks.Remove(task);
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
