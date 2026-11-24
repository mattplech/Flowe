// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Common;

/// <summary>
/// An entity that protects its own invariants and records what happens to it as domain events.
/// The unit of work collects the events when the use case commits (ADR 0006).
/// </summary>
public abstract class AggregateRoot
{
    private readonly List<IDomainEvent> _events = [];

    /// <summary>Returns the events recorded since the last call, and forgets them.</summary>
    public IReadOnlyList<IDomainEvent> PullEvents()
    {
        var events = _events.ToArray();
        _events.Clear();
        return events;
    }

    protected void Raise(IDomainEvent domainEvent) => _events.Add(domainEvent);
}
