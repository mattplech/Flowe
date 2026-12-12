// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Trash;
using Flowe.Application.Trash.EmptyTrash;
using Flowe.Application.Trash.GetTrash;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Trash;

/// <summary>
/// A project's trash (requirements §8.8). Its items are restored and deleted permanently where they
/// live: <c>POST …/restore</c> and <c>DELETE …/trash</c> on a task, column or tag.
/// </summary>
internal static class TrashEndpoints
{
    public static void MapTrashEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/projects/{project}/trash").WithTags("Trash");

        group.MapGet("", GetAsync)
            .WithName("GetTrash")
            .WithSummary("The project's trash: the columns in it or holding tasks in it, in board order, and the tags in it.")
            .WithDescription("Holds only what the user may see there: tasks with DeleteTask, columns with every task in them with ManageColumns, tags with ManageTags. Items are deleted permanently 30 days after they were deleted.")
            .Produces<TrashContents>()
            .ProducesErrors(401, 403, 404, 429);

        group.MapDelete("", EmptyAsync)
            .WithName("EmptyTrash")
            .WithSummary("Deletes everything in the project's trash that the user can see there permanently.")
            .WithDescription("Available in the browser only.")
            .Produces<TrashPurge>()
            .ProducesErrors(401, 403, 404, 429, 503);
    }

    private static async Task<IResult> GetAsync(
        string project,
        IQueryHandler<GetTrash, TrashContents> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetTrash(project), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> EmptyAsync(
        string project,
        ICommandHandler<EmptyTrash, TrashPurge> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new EmptyTrash(project), cancellationToken)).ToHttpResult(http, Results.Ok);
}
