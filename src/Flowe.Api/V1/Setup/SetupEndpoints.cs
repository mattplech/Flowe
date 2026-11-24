// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Setup.CompleteSetup;
using Flowe.Application.Setup.GetSystemStatus;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Setup;

/// <summary>First-run setup (requirements §6.2), and the status the web app reads before anyone signs in.</summary>
internal static class SetupEndpoints
{
    public static void MapSetupEndpoints(this IEndpointRouteBuilder api)
    {
        // Both work without signing in: there is nobody to sign in as before setup (requirements §4.3).
        var group = api.MapGroup("").WithTags("Setup").AllowAnonymous();

        group.MapGet("/system/status", GetStatusAsync)
            .WithName("GetSystemStatus")
            .WithSummary("Whether setup is required, and where the source code of the running version is.")
            .Produces<SystemStatus>();

        group.MapPost("/setup", CompleteSetupAsync)
            .WithName("CompleteSetup")
            .WithSummary("Creates the first user as Super Admin, with the setup code from the app's log.")
            .RequireRateLimiting(AnonymousRateLimit.PolicyName)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(400, 403, 409, 429, 503);
    }

    private static async Task<IResult> GetStatusAsync(
        IQueryHandler<GetSystemStatus, SystemStatus> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetSystemStatus(), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> CompleteSetupAsync(
        CompleteSetup request,
        ICommandHandler<CompleteSetup, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request, cancellationToken)).ToHttpResult(http, _ => Results.NoContent());
}
