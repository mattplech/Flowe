// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Sessions;
using Flowe.Domain.Users;

namespace Flowe.Application.Accounts;

/// <summary>Browser sessions (ADR 0010).</summary>
public interface ISessionRepository
{
    void Add(Session session);

    Task<Session?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The session a cookie's token belongs to, with its user, for authenticating a request. Nothing is tracked.</summary>
    Task<(Session Session, User User)?> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken);

    /// <summary>Writes the session's last activity directly, without loading it.</summary>
    Task RecordActivityAsync(Guid sessionId, DateTimeOffset now, CancellationToken cancellationToken);

    /// <summary>Deletes every session whose absolute expiry has passed, in one statement.</summary>
    Task<int> DeleteExpiredAsync(DateTimeOffset now, CancellationToken cancellationToken);
}
