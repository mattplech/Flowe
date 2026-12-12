// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Tags;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tasks.AddTaskTag;

internal sealed class AddTaskTagHandler(
    ProjectAccessContext projectAccess,
    ITagRepository tags,
    ITaskRepository tasks,
    ITaskReader taskReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<AddTaskTag, TaskDetail>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.UpdateTask, OperationCategory.ProjectWork);

    public async Task<Result<TaskDetail>> HandleAsync(AddTaskTag command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;

        // The tag is locked for share first, so it can't be deleted until the task has it, while
        // other tasks get it too (architecture: Concurrency).
        if ((await tags.LockForTasksAsync(access.ProjectId, [command.TagId], cancellationToken)) is not [var tag])
        {
            return Errors.TagNotFound;
        }

        if (await tasks.GetWithTagsAsync(access.ProjectId, TaskLocator.Parse(command.TaskKeyOrId), cancellationToken) is not { } task)
        {
            return Errors.TaskNotFound;
        }

        if (task.AddTag(TaskKeys.Of(access, task), tag, timeProvider.GetUtcNow()).Error is { } error)
        {
            return Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await TaskResults.ReadAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
    }
}
