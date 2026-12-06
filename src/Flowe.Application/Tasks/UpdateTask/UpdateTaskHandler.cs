// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks.UpdateTask;

internal sealed class UpdateTaskHandler(
    ProjectAccessContext projectAccess,
    ITaskRepository tasks,
    ITaskReader taskReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<UpdateTask, TaskDetail>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.UpdateTask, OperationCategory.ProjectWork);

    public async Task<Result<TaskDetail>> HandleAsync(UpdateTask command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        if (await tasks.GetForEditAsync(access.ProjectId, TaskLocator.Parse(command.TaskKeyOrId), cancellationToken) is not { } task)
        {
            return Errors.TaskNotFound;
        }

        var changes = command.Changes;
        var edits = new TaskFieldEdits(
            changes.Title is null ? null : TaskTitle.Create(changes.Title),
            changes.Description is null ? null : MarkdownText.Create(changes.Description, TaskItem.DescriptionMaxLength),
            changes.Priority?.ToDomain(),
            changes.DueAt.HasValue ? new DueDateEdit(changes.DueAt.Value?.ToUniversalTime()) : null);
        if (task.Update(TaskKeys.Of(access, task), edits, changes.Version, timeProvider.GetUtcNow()).Error is { } error)
        {
            return error == Versions.Conflict
                ? Errors.Conflict(await TaskResults.ReadAsync(taskReader, access.ProjectId, task.Id, cancellationToken))
                : Errors.FromDomain(error);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await TaskResults.ReadAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
    }
}
