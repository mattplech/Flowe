// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Domain.Settings;

namespace Flowe.Application.Setup;

/// <summary>Completing first-run setup is part of the account lifecycle the audit log records (requirements §10.2).</summary>
internal sealed class SetupAuditing(AuditRecorder auditRecorder) : IInTransactionEventHandler<SetupCompleted>
{
    public Task HandleAsync(SetupCompleted domainEvent, CancellationToken cancellationToken) =>
        auditRecorder.RecordAsync(AuditActions.SetupCompleted, domainEvent.SuperAdminId, cancellationToken);
}
