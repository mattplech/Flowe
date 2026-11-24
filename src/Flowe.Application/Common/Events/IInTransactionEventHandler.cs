// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using Flowe.Domain.Common;

namespace Flowe.Application.Common.Events;

/// <summary>
/// Runs inside the command's transaction, before it commits: the activity and audit log writers.
/// If it fails, the whole change fails, so data and logs never diverge (ADR 0006). It must be fast
/// and must not call external services.
/// </summary>
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "Handles domain events, not .NET events; the name comes from ADR 0006.")]
public interface IInTransactionEventHandler<in TEvent>
    where TEvent : IDomainEvent
{
    Task HandleAsync(TEvent domainEvent, CancellationToken cancellationToken);
}
