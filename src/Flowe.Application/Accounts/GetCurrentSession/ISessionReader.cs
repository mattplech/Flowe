// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Accounts.GetCurrentSession;

/// <summary>The read side of sessions: projections straight into DTOs, without change tracking (architecture: Persistence).</summary>
public interface ISessionReader
{
    Task<CurrentSession?> GetCurrentAsync(Guid sessionId, CancellationToken cancellationToken);
}
