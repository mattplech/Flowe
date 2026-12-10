// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Domain.Users;

namespace Flowe.Application.Registration;

/// <summary>Registration is part of the account lifecycle, recorded with the invite link used (requirements §10.2).</summary>
internal sealed class RegistrationAuditing(AuditRecorder auditRecorder) : IInTransactionEventHandler<UserRegistered>
{
    public Task HandleAsync(UserRegistered domainEvent, CancellationToken cancellationToken) =>
        auditRecorder.RecordAsync(
            AuditActions.UserRegistered,
            domainEvent.UserId,
            cancellationToken,
            changes: domainEvent.InviteLinkId is { } inviteLinkId
                ? [new FieldChange("inviteLink", null, inviteLinkId.ToString())]
                : null);
}
