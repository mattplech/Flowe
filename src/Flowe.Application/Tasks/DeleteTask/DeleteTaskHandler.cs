// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tasks.DeleteTask;

internal sealed class DeleteTaskHandler(
    ProjectAccessContext projectAccess,
    IActorContext actorContext,
    ITaskRepository tasks,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<DeleteTask, Unit>, IHasPolicy
{
    /// <summary>Project work: the trash keeps what is deleted restorable (architecture: Operation categories).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.DeleteTask, OperationCategory.ProjectWork);

    public async Task<Result<Unit>> HandleAsync(DeleteTask command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        if (await tasks.GetForDeleteAsync(access.ProjectId, TaskLocator.Parse(command.TaskKeyOrId), cancellationToken) is not { } task)
        {
            return Errors.TaskNotFound;
        }

        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Deleting a task needs a signed-in user.");
        task.MoveToTrash(TaskKeys.Of(access, task), userId, timeProvider.GetUtcNow());
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
