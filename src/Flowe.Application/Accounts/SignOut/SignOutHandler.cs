// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Accounts.SignOut;

internal sealed class SignOutHandler(
    IActorContext actorContext,
    ISessionRepository sessions,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<SignOut, Unit>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.SignInAndCredentials);

    public async Task<Result<Unit>> HandleAsync(SignOut command, CancellationToken cancellationToken)
    {
        // Browser-only, so the credential is always a session.
        var sessionId = actorContext.Actor?.CredentialId
            ?? throw new InvalidOperationException("Signing out needs the session the request came with.");

        if (await sessions.FindAsync(sessionId, cancellationToken) is { } session)
        {
            session.Revoke(timeProvider.GetUtcNow());
            await unitOfWork.CommitAsync(cancellationToken);
        }

        return Unit.Value;
    }
}
