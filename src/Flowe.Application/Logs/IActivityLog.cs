// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Logs;

/// <summary>
/// Adds entries to the activity log, in the transaction of the change they record (ADR 0006), and
/// moves the last change time of their projects to the entries' time, never backwards (ADR 0042).
/// </summary>
public interface IActivityLog
{
    void Add(ActivityLogEntry entry);
}
