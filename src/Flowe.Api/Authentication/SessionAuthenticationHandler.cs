// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Flowe.Api.Http;
using Flowe.Application.Accounts.SessionAuthentication;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Results;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flowe.Api.Authentication;

/// <summary>
/// Reads the session cookie and lets the Application layer decide whether it is still valid; this
/// handler only carries the answer (ADR 0010). Cookies are accepted under <c>/api</c> and
/// <c>/hubs</c> only, never at <c>/mcp</c> (architecture: Authentication, Credentials).
/// </summary>
internal sealed class SessionAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    SessionAuthenticator authenticator,
    ActorContext actorContext,
    SessionCookie cookie) : AuthenticationHandler<AuthenticationSchemeOptions>(options, loggerFactory, encoder)
{
    public const string SchemeName = "Session";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Path.StartsWithSegments(ApiPaths.Root) && !Request.Path.StartsWithSegments(ApiPaths.Hubs))
        {
            return AuthenticateResult.NoResult();
        }

        if (!Request.Cookies.TryGetValue(cookie.Name, out var token))
        {
            return AuthenticateResult.NoResult();
        }

        if (await authenticator.AuthenticateAsync(token, Context.RequestAborted) is not { } session)
        {
            return AuthenticateResult.Fail("The session has ended.");
        }

        actorContext.Set(session.Actor);
        Context.Features.Set(new SessionFeature(session));
        var userId = session.Actor.UserId?.ToString("D", CultureInfo.InvariantCulture) ?? "";
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, userId)], SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    /// <summary>The same Problem Details as every other error, rather than a redirect to a sign-in page.</summary>
    protected override Task HandleChallengeAsync(AuthenticationProperties properties) =>
        ApiResults.Problem(Errors.Unauthenticated, Context).ExecuteAsync(Context);
}
