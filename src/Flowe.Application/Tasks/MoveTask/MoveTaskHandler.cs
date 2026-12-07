// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks.MoveTask;

internal sealed class MoveTaskHandler(
    ProjectAccessContext projectAccess,
    ITaskRepository tasks,
    ITaskReader taskReader,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<MoveTask, TaskSummary>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.UpdateTask, OperationCategory.ProjectWork);

    public async Task<Result<TaskSummary>> HandleAsync(MoveTask command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        var target = command.Target;
        var locator = TaskLocator.Parse(command.TaskKeyOrId);
        if (await tasks.GetForMoveAsync(access.ProjectId, locator, target.ColumnId, cancellationToken) is not { } move)
        {
            return Errors.TaskNotFound;
        }

        if (move.Target is not { } column)
        {
            return Errors.ColumnNotFound;
        }

        var task = move.Task;
        var placement = TaskPlacement.Resolve(move.TargetTasks, task.Id, target.After, target.Before);
        if (placement.IsUnchanged)
        {
            return await TaskResults.ReadSummaryAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
        }

        var key = TaskKeys.Of(access, task);
        var now = timeProvider.GetUtcNow();
        if (placement.Rebalanced is { } rebalanced)
        {
            // The column's keys have grown too long: every task of it gets a new one, in one transaction.
            var others = await tasks.GetColumnForRebalanceAsync(access.ProjectId, column.Id, cancellationToken);
            foreach (var place in rebalanced)
            {
                if (place.Id == task.Id)
                {
                    task.MoveTo(key, move.Source, column, place.OrderKey, now);
                }
                else
                {
                    others.Single(other => other.Id == place.Id).Rebalance(place.OrderKey);
                }
            }
        }
        else
        {
            task.MoveTo(key, move.Source, column, placement.OrderKey!, now);
        }

        await unitOfWork.CommitAsync(cancellationToken);
        return await TaskResults.ReadSummaryAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
    }
}
