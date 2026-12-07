// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Boards;
using Flowe.Application.Boards.GetBoard;
using Flowe.Application.Common.Requests;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Boards;

/// <summary>A project's board (requirements §8.1).</summary>
internal static class BoardEndpoints
{
    public static void MapBoardEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("").WithTags("Boards");

        group.MapGet("/projects/{project}/board", GetAsync)
            .WithName("GetBoard")
            .WithSummary("A project's board: the project, its columns in board order and the user's permissions.")
            .WithDescription("The project is named by its key or its ID. Rate-limited per user: 60 board loads a minute by default.")
            .Produces<Board>()
            .ProducesErrors(401, 403, 404, 409, 429);
    }

    private static async Task<IResult> GetAsync(
        string project,
        IQueryHandler<GetBoard, Board> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetBoard(project), cancellationToken)).ToHttpResult(http, Results.Ok);
}
