// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using Flowe.Domain.Common;

namespace Flowe.Application.Common.Events;

/// <summary>
/// Runs once the command's transaction has committed, so it only ever reacts to changes that
/// happened. Its failures are logged and never fail the command (ADR 0006).
/// </summary>
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "Handles domain events, not .NET events; the name comes from ADR 0006.")]
public interface IAfterCommitEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}
