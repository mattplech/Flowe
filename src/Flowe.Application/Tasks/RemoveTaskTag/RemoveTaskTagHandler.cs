// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Tags;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tasks.RemoveTaskTag;

internal sealed class RemoveTaskTagHandler(
    ProjectAccessContext projectAccess,
    ITagRepository tags,
    ITaskRepository tasks,
    ITaskReader taskReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RemoveTaskTag, TaskDetail>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.UpdateTask, OperationCategory.ProjectWork);

    public async Task<Result<TaskDetail>> HandleAsync(RemoveTaskTag command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        if (await tasks.GetWithTagsAsync(access.ProjectId, TaskLocator.Parse(command.TaskKeyOrId), cancellationToken) is not { } task)
        {
            return Errors.TaskNotFound;
        }

        // A tag deleted meanwhile has left every task already, so there is nothing to remove.
        if (await tags.FindNameAsync(access.ProjectId, command.TagId, cancellationToken) is { } name)
        {
            task.RemoveTag(TaskKeys.Of(access, task), command.TagId, name, timeProvider.GetUtcNow());
            await unitOfWork.CommitAsync(cancellationToken);
        }

        return await TaskResults.ReadAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
    }
}
