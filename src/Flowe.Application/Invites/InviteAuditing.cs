// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Domain.Invites;

namespace Flowe.Application.Invites;

/// <summary>Creating and revoking invite links use ManageInvites, so both are audited (requirements §6.7, §10.2).</summary>
internal sealed class InviteAuditing(AuditRecorder auditRecorder)
    : IInTransactionEventHandler<InviteLinkCreated>, IInTransactionEventHandler<InviteLinkRevoked>
{
    public Task HandleAsync(InviteLinkCreated domainEvent, CancellationToken cancellationToken) =>
        auditRecorder.RecordAsync(
            AuditActions.InviteLinkCreated,
            targetUserId: null,
            cancellationToken,
            changes:
            [
                new FieldChange("inviteLink", null, domainEvent.InviteLinkId.ToString()),
                new FieldChange("expiresAt", null, domainEvent.ExpiresAt.ToString("O", CultureInfo.InvariantCulture)),
            ]);

    public Task HandleAsync(InviteLinkRevoked domainEvent, CancellationToken cancellationToken) =>
        auditRecorder.RecordAsync(
            AuditActions.InviteLinkRevoked,
            targetUserId: null,
            cancellationToken,
            changes:
            [
                new FieldChange("inviteLink", domainEvent.InviteLinkId.ToString(), null),
                new FieldChange("createdBy", domainEvent.CreatedByUserId.ToString(), null),
            ]);
}
