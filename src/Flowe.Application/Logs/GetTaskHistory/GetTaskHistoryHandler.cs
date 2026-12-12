// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Tasks;
using Flowe.Domain.Projects;

namespace Flowe.Application.Logs.GetTaskHistory;

internal sealed class GetTaskHistoryHandler(ProjectAccessContext projectAccess, IActivityLogReader activityLog)
    : IQueryHandler<GetTaskHistory, TaskHistoryPage>, IHasPolicy
{
    /// <summary>Task history is read from the activity log, under its permission and rate limit (requirements §10.1).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ViewActivityLog, OperationCategory.ProjectWork).WithRateLimits(RateLimitClass.LogQueries);

    public async Task<Result<TaskHistoryPage>> HandleAsync(GetTaskHistory query, CancellationToken cancellationToken)
    {
        var projectId = projectAccess.Access.ProjectId;
        return await activityLog.FindTaskIdAsync(projectId, TaskLocator.Parse(query.TaskKeyOrId), cancellationToken) is { } taskId
            ? await activityLog.ListTaskHistoryAsync(
                projectId,
                taskId,
                ActivityCursor.TryParse(query.Cursor),
                Paging.LimitOf(query.Limit),
                cancellationToken)
            : Errors.TaskNotFound;
    }
}
