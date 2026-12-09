// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks.AddTaskAssignee;

internal sealed class AddTaskAssigneeHandler(
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    ITaskRepository tasks,
    ITaskReader taskReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<AddTaskAssignee, TaskDetail>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.UpdateTask, OperationCategory.ProjectWork);

    public async Task<Result<TaskDetail>> HandleAsync(AddTaskAssignee command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;

        // The project is locked for share first, so the member's role can't change until the
        // assignment is saved, while other assignments go ahead (architecture: Concurrency).
        var roles = await projects.LockMemberRolesAsync(access.ProjectId, [command.UserId], cancellationToken);
        if (await tasks.GetWithAssigneesAsync(access.ProjectId, TaskLocator.Parse(command.TaskKeyOrId), cancellationToken) is not { } task)
        {
            return Errors.TaskNotFound;
        }

        var role = roles.TryGetValue(command.UserId, out var roleId) ? ProjectRole.ById(roleId) : null;
        var key = TaskKey.Of(ProjectKey.Create(access.ProjectKey), task.Number);
        if (task.Assign(key, command.UserId, role, timeProvider.GetUtcNow()).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await TaskResults.ReadAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
    }
}
