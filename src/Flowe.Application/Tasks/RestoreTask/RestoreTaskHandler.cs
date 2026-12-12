// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Trash;
using Flowe.Domain.Ordering;
using Flowe.Domain.Projects;

namespace Flowe.Application.Tasks.RestoreTask;

internal sealed class RestoreTaskHandler(
    ProjectAccessContext projectAccess,
    ITaskRepository tasks,
    ITaskReader taskReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<RestoreTask, TaskSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.DeleteTask, OperationCategory.ProjectWork);

    public async Task<Result<TaskSummary>> HandleAsync(RestoreTask command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        var targetColumnId = command.Target?.ColumnId;
        var restore = await tasks.GetForRestoreAsync(access.ProjectId, TaskLocator.Parse(command.TaskKeyOrId), targetColumnId, cancellationToken);

        // A task the user can't see in the trash is reported like one that isn't there (requirements §8.8).
        if (restore is null || !TrashRules.CanSeeTask(access, restore.OwnInTrash))
        {
            return Errors.TaskNotFound;
        }

        var task = restore.Task;
        var toOwn = targetColumnId is null || targetColumnId == restore.Own.Id;
        if (!toOwn && restore.Target is null)
        {
            return Errors.ColumnNotFound;
        }

        if (toOwn && restore.OwnInTrash)
        {
            return Errors.TaskColumnInTrash;
        }

        if (toOwn && !task.IsInTrash)
        {
            // On the board already, perhaps restored by someone else meanwhile.
            return await TaskResults.ReadSummaryAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
        }

        // Back to its own place, which stayed reserved, or to the bottom of another column
        // (architecture: Ordering algorithm).
        var target = toOwn ? restore.Own : restore.Target!;
        var orderKey = toOwn ? null : OrderKey.Between(restore.TargetLastOrderKey, null);
        task.Restore(TaskKeys.Of(access, task), restore.Own, target, orderKey, timeProvider.GetUtcNow());
        await unitOfWork.CommitAsync(cancellationToken);
        return await TaskResults.ReadSummaryAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
    }
}
