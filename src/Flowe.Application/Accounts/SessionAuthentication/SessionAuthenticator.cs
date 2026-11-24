// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Security;

namespace Flowe.Application.Accounts.SessionAuthentication;

/// <summary>
/// Turns a session cookie into an actor, for the authentication handler in the API (ADR 0010).
/// Every request is checked again: revocation, expiry and the user's status.
/// </summary>
public sealed class SessionAuthenticator(ISessionRepository sessions, ISecretGenerator secrets, TimeProvider timeProvider)
{
    /// <summary>Far longer than any token Flowe issues; anything longer isn't worth hashing.</summary>
    private const int MaxTokenLength = 128;

    /// <returns>The session, or nothing when the token is unknown, revoked or expired, or the user can't sign in.</returns>
    public async Task<AuthenticatedSession?> AuthenticateAsync(string token, CancellationToken cancellationToken)
    {
        if (token.Length is 0 or > MaxTokenLength)
        {
            return null;
        }

        var now = timeProvider.GetUtcNow();
        if (await sessions.FindByTokenHashAsync(secrets.Hash(token), cancellationToken) is not var (session, user)
            || !session.IsValidAt(now)
            || !user.CanSignIn)
        {
            return null;
        }

        if (session.IsActivityOutdatedAt(now))
        {
            await sessions.RecordActivityAsync(session.Id, now, cancellationToken);
        }

        return new AuthenticatedSession(
            Actor.BrowserSession(user.Id, session.Id, session.ReauthenticatedAt, user.TimeZone.Value),
            session.CsrfToken);
    }
}
