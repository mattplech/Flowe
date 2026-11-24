// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Logs;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class ActivityLog(FloweDbContext db) : IActivityLog
{
    public void Add(ActivityLogEntry entry) => db.ActivityLog.Add(entry);
}
