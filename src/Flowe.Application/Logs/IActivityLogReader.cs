// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>The read side of the activity log: pages of entries, newest first, projected straight into DTOs.</summary>
public interface IActivityLogReader
{
    /// <summary>A page of the project's entries that match the filter, after the cursor.</summary>
    Task<ActivityPage> ListAsync(Guid projectId, ActivityFilter filter, ActivityCursor? after, int limit, CancellationToken cancellationToken);

    /// <summary>The ID of a task of the project; none when there is no such task.</summary>
    Task<Guid?> FindTaskIdAsync(Guid projectId, Tasks.TaskLocator task, CancellationToken cancellationToken);

    /// <summary>A page of the task's history after the cursor, with the number of its entries in all.</summary>
    Task<TaskHistoryPage> ListTaskHistoryAsync(Guid projectId, Guid taskId, ActivityCursor? after, int limit, CancellationToken cancellationToken);
}

/// <summary>Which entries of a project's log to list; each part left out matches every entry.</summary>
/// <param name="UserId">Only changes this user made.</param>
/// <param name="Actions">Only these actions.</param>
/// <param name="From">Only entries at or after this instant.</param>
/// <param name="Before">Only entries before this instant.</param>
public sealed record ActivityFilter(Guid? UserId, IReadOnlyList<string>? Actions, DateTimeOffset? From, DateTimeOffset? Before);
