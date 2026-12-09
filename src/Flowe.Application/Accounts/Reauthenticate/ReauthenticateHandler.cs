// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Accounts.Reauthenticate;

/// <summary>
/// Records the confirmation on the session, so sensitive actions are allowed for the next 15
/// minutes. Recovery codes will never count here (requirements §6.4); the growing delays after
/// wrong passwords arrive with step 8, and until then the HTTP layer limits attempts per IP address,
/// as at sign-in.
/// </summary>
internal sealed class ReauthenticateHandler(
    IActorContext actorContext,
    ISessionRepository sessions,
    IAccountCredentials credentials,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<Reauthenticate, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.SignInAndCredentials);

    public static FieldError WrongPassword { get; } = new("wrong_password", "Wrong password. Try again.");

    public async Task<Result<Unit>> HandleAsync(Reauthenticate command, CancellationToken cancellationToken)
    {
        var actor = actorContext.Actor
            ?? throw new InvalidOperationException("Re-authentication needs the signed-in user.");
        var sessionId = actor.CredentialId
            ?? throw new InvalidOperationException("Re-authentication needs the session the request came with.");

        if (!await credentials.VerifyPasswordAsync(actor.UserId, command.Password, cancellationToken))
        {
            return Errors.Validation("password", WrongPassword);
        }

        // Signed out in another tab between authentication and this request.
        if (await sessions.FindAsync(sessionId, cancellationToken) is not { } session)
        {
            return Errors.Unauthenticated;
        }

        session.Reauthenticate(timeProvider.GetUtcNow());
        await unitOfWork.CommitAsync(cancellationToken);
        return Unit.Value;
    }
}
