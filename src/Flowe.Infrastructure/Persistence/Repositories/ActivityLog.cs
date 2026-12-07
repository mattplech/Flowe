// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Logs;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

/// <summary>
/// The activity log of one unit of work. Besides the entries, it remembers the latest change per
/// project, which <see cref="UnitOfWork"/> writes just before the commit (ADR 0042).
/// </summary>
internal sealed class ActivityLog(FloweDbContext db) : IActivityLog
{
    private readonly Dictionary<Guid, DateTimeOffset> _lastChanges = [];

    public void Add(ActivityLogEntry entry)
    {
        db.ActivityLog.Add(entry);
        if (!_lastChanges.TryGetValue(entry.ProjectId, out var latest) || entry.OccurredAt > latest)
        {
            _lastChanges[entry.ProjectId] = entry.OccurredAt;
        }
    }

    /// <summary>
    /// Moves each changed project's last change time forwards. The update locks the project's row
    /// until the commit; it is the last lock a transaction takes, after every other (ADR 0042).
    /// </summary>
    public async Task WriteLastChangesAsync(CancellationToken cancellationToken)
    {
        foreach (var (projectId, changedAt) in _lastChanges.OrderBy(change => change.Key))
        {
            await db.Database.ExecuteSqlAsync(
                $"UPDATE project_last_changes SET changed_at = GREATEST(changed_at, {changedAt}) WHERE project_id = {projectId}",
                cancellationToken);
        }

        _lastChanges.Clear();
    }
}
