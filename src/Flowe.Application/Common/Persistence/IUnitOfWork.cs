// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Application.Common.Persistence;

/// <summary>
/// One command's changes, committed in one transaction together with the activity and audit
/// entries its domain events produce (ADR 0006). Row locks are taken by repository methods, which
/// the unit of work checks against the fixed lock order (ADR 0007).
/// </summary>
public interface IUnitOfWork
{
    /// <summary>
    /// Called by the pipeline for every command. The database transaction begins only when the
    /// handler first uses the database, so work before that holds no connection and no lock.
    /// Disposing the scope rolls back whatever wasn't committed.
    /// </summary>
    IAsyncDisposable Open();

    /// <summary>Records an event that no aggregate raised, such as a sign-in for a name that matches no account.</summary>
    void Record(IDomainEvent domainEvent);

    /// <summary>
    /// Runs the in-transaction event handlers, saves and commits, then runs the after-commit
    /// handlers, whose failures are logged and never fail the command.
    /// </summary>
    Task CommitAsync(CancellationToken cancellationToken);
}
