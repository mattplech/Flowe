// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks.RemoveTaskAssignee;

internal sealed class RemoveTaskAssigneeHandler(
    ProjectAccessContext projectAccess,
    ITaskRepository tasks,
    ITaskReader taskReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RemoveTaskAssignee, TaskDetail>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.UpdateTask, OperationCategory.ProjectWork);

    public async Task<Result<TaskDetail>> HandleAsync(RemoveTaskAssignee command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        if (await tasks.GetWithAssigneesAsync(access.ProjectId, TaskLocator.Parse(command.TaskKeyOrId), cancellationToken) is not { } task)
        {
            return Errors.TaskNotFound;
        }

        task.Unassign(TaskKey.Of(ProjectKey.Create(access.ProjectKey), task.Number), command.UserId, timeProvider.GetUtcNow());
        await unitOfWork.CommitAsync(cancellationToken);
        return await TaskResults.ReadAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
    }
}
