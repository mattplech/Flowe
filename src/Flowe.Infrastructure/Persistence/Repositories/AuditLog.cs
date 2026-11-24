// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Logs;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class AuditLog(FloweDbContext db) : IAuditLog
{
    public void Add(AuditLogEntry entry) => db.AuditLog.Add(entry);
}
