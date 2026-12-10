// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Domain.Common;

namespace Flowe.Application.Logs;

/// <summary>A read-only operation used a system permission, such as listing invites (requirements §6.7).</summary>
internal sealed record SystemPermissionUsed(string Action) : IDomainEvent;

/// <summary>Every use of a system permission is audited, read-only ones included (requirements §10.2).</summary>
internal sealed class SystemPermissionAuditing(AuditRecorder auditRecorder) : IInTransactionEventHandler<SystemPermissionUsed>
{
    public Task HandleAsync(SystemPermissionUsed domainEvent, CancellationToken cancellationToken) =>
        auditRecorder.RecordAsync(domainEvent.Action, targetUserId: null, cancellationToken);
}
