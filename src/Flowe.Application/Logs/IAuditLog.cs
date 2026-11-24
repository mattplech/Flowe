// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>Adds entries to the audit log, in the transaction of the change they record (ADR 0006).</summary>
public interface IAuditLog
{
    void Add(AuditLogEntry entry);
}
