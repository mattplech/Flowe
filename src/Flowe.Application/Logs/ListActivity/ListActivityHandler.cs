// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Common.Time;
using Flowe.Domain.Projects;

namespace Flowe.Application.Logs.ListActivity;

internal sealed class ListActivityHandler(ProjectAccessContext projectAccess, IActorContext actorContext, IActivityLogReader activityLog)
    : IQueryHandler<ListActivity, ActivityPage>, IHasPolicy
{
    /// <summary>Log queries are rate-limited per user (architecture: Rate limiting).</summary>
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.ViewActivityLog, OperationCategory.ProjectWork).WithRateLimits(RateLimitClass.LogQueries);

    public async Task<Result<ActivityPage>> HandleAsync(ListActivity query, CancellationToken cancellationToken)
    {
        var timeZone = actorContext.Actor?.TimeZoneId
            ?? throw new InvalidOperationException("Project requests are made by a signed-in user.");
        var filter = new ActivityFilter(
            query.User,
            query.Group is { } group ? ActivityGroups.ActionsOf(group) : null,
            query.From is { } from ? StartOf(from, timeZone) : null,
            query.To is { } to ? StartOf(to.AddDays(1), timeZone) : null);

        return await activityLog.ListAsync(
            projectAccess.Access.ProjectId,
            filter,
            ActivityCursor.TryParse(query.Cursor),
            Paging.LimitOf(query.Limit),
            cancellationToken);
    }

    /// <summary>The instant a day starts in the user's time zone (requirements §14.4).</summary>
    private static DateTimeOffset StartOf(DateOnly day, string timeZone) =>
        UserTime.FromLocal(day.ToDateTime(TimeOnly.MinValue), timeZone).ToUniversalTime();
}
