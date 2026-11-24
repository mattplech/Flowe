// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Accounts.GetCurrentSession;

internal sealed class GetCurrentSessionHandler(IActorContext actorContext, ISessionReader sessions)
    : IQueryHandler<GetCurrentSession, CurrentSession>, IHasPolicy
{
    public static OperationPolicy Policy { get; } = OperationPolicy.User(OperationCategory.SignInAndCredentials);

    public async Task<Result<CurrentSession>> HandleAsync(GetCurrentSession query, CancellationToken cancellationToken)
    {
        var sessionId = actorContext.Actor?.CredentialId
            ?? throw new InvalidOperationException("Loading the session needs the session the request came with.");

        // Signed out in another tab between authentication and this query.
        return await sessions.GetCurrentAsync(sessionId, cancellationToken) is { } session
            ? session
            : Errors.Unauthenticated;
    }
}
