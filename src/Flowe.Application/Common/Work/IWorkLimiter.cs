// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Work;

/// <summary>
/// Caps how much expensive work runs at the same time, with a short queue per kind of work, so a
/// burst can't exhaust the server's CPU or memory (requirements §14.3, ADR 0018).
/// </summary>
public interface IWorkLimiter
{
    /// <summary>Waits for a free slot, then runs the work.</summary>
    /// <exception cref="Persistence.ServerBusyException">The queue is full, or the wait took too long.</exception>
    Task<T> RunAsync<T>(WorkKind kind, Func<T> work, CancellationToken cancellationToken);
}
