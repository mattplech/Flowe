// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Accounts.Reauthenticate;
using Flowe.Application.Accounts.SignIn;
using Flowe.Application.Accounts.SignOut;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.Authentication;

/// <summary>
/// The endpoints the web app's sign-in uses. They aren't versioned like the rest of the API: only
/// the web app calls them, and it is deployed together with the server (ADR 0015).
/// </summary>
internal static class SessionEndpoints
{
    public static void MapSessionEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("").WithTags("Session");

        group.MapPost("/auth/sign-in", SignInAsync)
            .WithName("SignIn")
            .AllowAnonymous()
            .WithSummary("Signs in with a username and password, and sets the session cookie.")
            .RequireRateLimiting(AnonymousRateLimit.PolicyName)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(400, 401, 403, 409, 429, 503);

        group.MapGet("/session", GetSessionAsync)
            .WithName("GetSession")
            .WithSummary("The signed-in user and the session's CSRF token.")
            .Produces<CurrentSession>()
            .ProducesErrors(401, 403, 409);

        // Wrong passwords count against the same per-IP limit as at sign-in (requirements §6.4).
        group.MapPost("/session/reauthenticate", ReauthenticateAsync)
            .WithName("Reauthenticate")
            .WithSummary("Confirms the signed-in user's identity with their password, for sensitive actions in the next 15 minutes.")
            .RequireRateLimiting(AnonymousRateLimit.PolicyName)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(400, 401, 403, 409, 429, 503);

        group.MapDelete("/session", SignOutAsync)
            .WithName("SignOut")
            .WithSummary("Ends the current session and removes its cookie.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 409, 429);
    }

    private static async Task<IResult> SignInAsync(
        SignIn request,
        ICommandHandler<SignIn, SignedIn> handler,
        SessionCookie cookie,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(request, cancellationToken);
        return result.ToHttpResult(http, signedIn =>
        {
            cookie.Append(http.Response, signedIn.SessionToken, signedIn.ExpiresAt);
            return Results.NoContent();
        });
    }

    private static async Task<IResult> GetSessionAsync(
        IQueryHandler<GetCurrentSession, CurrentSession> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetCurrentSession(), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> ReauthenticateAsync(
        Reauthenticate request,
        ICommandHandler<Reauthenticate, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request, cancellationToken)).ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> SignOutAsync(
        ICommandHandler<SignOut, Unit> handler,
        SessionCookie cookie,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SignOut(), cancellationToken);
        return result.ToHttpResult(http, _ =>
        {
            cookie.Delete(http.Response);
            return Results.NoContent();
        });
    }
}
