// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Registration.CheckInviteLink;
using Flowe.Application.Registration.Register;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Registration;

/// <summary>
/// The registration page (requirements §6.3). Both work without signing in and are limited per IP
/// address. Invite tokens travel in the body, never in the address (ADR 0029).
/// </summary>
internal static class RegistrationEndpoints
{
    public static void MapRegistrationEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/registration").WithTags("Registration").AllowAnonymous()
            .RequireRateLimiting(AnonymousRateLimit.PolicyName);

        group.MapPost("", RegisterAsync)
            .WithName("Register")
            .WithSummary("Creates an account with the User role, using up the invite link if one is given.")
            .WithDescription("Without a usable invite link, works only while registration is open (FLOWE_REGISTRATION=open).")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(400, 403, 409, 429, 503);

        group.MapPost("/invite-check", CheckInviteAsync)
            .WithName("CheckInviteLink")
            .WithSummary("Whether an invite link can still be used. Checking never uses it up.")
            .Produces<InviteLinkCheck>()
            .ProducesErrors(400, 403, 409, 429);
    }

    private static async Task<IResult> RegisterAsync(
        Register request,
        ICommandHandler<Register, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request, cancellationToken)).ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> CheckInviteAsync(
        CheckInviteLink request,
        IQueryHandler<CheckInviteLink, InviteLinkCheck> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request, cancellationToken)).ToHttpResult(http, Results.Ok);
}
