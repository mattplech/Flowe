// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Domain.Sessions;

namespace Flowe.Application.Accounts;

/// <summary>
/// Successful and failed sign-ins are security events (requirements §10.2). Attempts that the
/// rate limit refuses before the password is checked never get this far, so bots can't flood the log.
/// </summary>
internal sealed class SignInAuditing(AuditRecorder auditRecorder)
    : IInTransactionEventHandler<UserSignedIn>, IInTransactionEventHandler<SignInFailed>
{
    public Task HandleAsync(UserSignedIn domainEvent, CancellationToken cancellationToken) =>
        auditRecorder.RecordAsync(AuditActions.SignedIn, domainEvent.UserId, cancellationToken);

    public Task HandleAsync(SignInFailed domainEvent, CancellationToken cancellationToken) =>
        auditRecorder.RecordAsync(AuditActions.SignInFailed, domainEvent.UserId, cancellationToken, domainEvent.EnteredUsername);
}
