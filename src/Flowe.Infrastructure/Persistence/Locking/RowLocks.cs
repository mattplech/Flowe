// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Locking;

/// <summary>
/// Row locks for EF queries, which have no locking clause of their own. A query tag carries the
/// lock to <see cref="RowLockInterceptor"/>, which checks the lock order and appends the clause.
/// A locking query must not join other tables: the clause would lock their rows too.
/// </summary>
public static class RowLocks
{
    internal const string TagPrefix = "flowe:lock:";

    /// <summary>
    /// Locks the rows the query returns until the transaction ends. Other transactions can still
    /// read them, and insert rows that refer to them, such as new tasks in a locked column (ADR 0007).
    /// </summary>
    public static IQueryable<T> ForNoKeyUpdate<T>(this IQueryable<T> query, LockLevel level) =>
        query.TagWith($"{TagPrefix}{level}:FOR NO KEY UPDATE");

    /// <summary>Locks rows that the command relies on but doesn't change, such as a tag being added to a task.</summary>
    public static IQueryable<T> ForShare<T>(this IQueryable<T> query, LockLevel level) =>
        query.TagWith($"{TagPrefix}{level}:FOR SHARE");
}
