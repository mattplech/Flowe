// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Boards;
using Flowe.Application.Columns.CreateColumn;
using Flowe.Application.Columns.DeleteColumn;
using Flowe.Application.Columns.MoveColumn;
using Flowe.Application.Columns.RestoreColumn;
using Flowe.Application.Columns.SetSortMode;
using Flowe.Application.Columns.UpdateColumn;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Trash.PurgeColumn;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Columns;

/// <summary>A project's columns (requirements §8.2). Columns are addressed by ID, within their project.</summary>
internal static class ColumnEndpoints
{
    public static void MapColumnEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/projects/{project}/columns").WithTags("Columns");

        group.MapPost("", CreateAsync)
            .WithName("CreateColumn")
            .WithSummary("Adds a slate column named \"Column N\", with the smallest unused N, last before the done column.")
            .Produces<BoardColumn>(StatusCodes.Status201Created)
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        group.MapPatch("/{columnId:guid}", UpdateAsync)
            .WithName("UpdateColumn")
            .WithSummary("Renames or recolors a column; a field left out stays as it is.")
            .WithDescription("With version, an edit of a column changed since is refused with 409 concurrency.conflict, whose current field holds the column as it is now. A name of a column in the trash is refused with 409 column.name_in_trash, whose current field holds that column's id and name.")
            .Produces<BoardColumn>()
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapPost("/{columnId:guid}/move", MoveAsync)
            .WithName("MoveColumn")
            .WithSummary("Moves a column right after another, or right before another, or last before the done column.")
            .WithDescription("A neighbour that is no longer a column of the project is ignored. The done column doesn't move, and no column goes after it.")
            .Produces<BoardColumn>()
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapPut("/{columnId:guid}/sort-mode", SetSortModeAsync)
            .WithName("SetColumnSortMode")
            .WithSummary("Sets how you see the column's tasks. Personal: other members' columns don't change.")
            .WithDescription("The board always returns tasks in manual order; the client sorts them, falling back to the manual order on ties.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapDelete("/{columnId:guid}", DeleteAsync)
            .WithName("DeleteColumn")
            .WithSummary("Moves a column with its tasks to the project's trash, from which it can be restored for 30 days. The done column can't be deleted.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        group.MapPost("/{columnId:guid}/restore", RestoreAsync)
            .WithName("RestoreColumn")
            .WithSummary("Takes a column out of the trash at its own place, with the tasks deleted together with it.")
            .WithDescription("Tasks deleted on their own before the column stay in the trash. Restoring a column that is on the board changes nothing.")
            .Produces<BoardColumn>()
            .ProducesErrors(401, 403, 404, 429, 503);

        group.MapDelete("/{columnId:guid}/trash", PurgeAsync)
            .WithName("PurgeColumn")
            .WithSummary("Deletes a column in the trash permanently, with every task in it.")
            .WithDescription("Available in the browser only.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 429, 503);
    }

    private static async Task<IResult> CreateAsync(
        string project,
        ICommandHandler<CreateColumn, BoardColumn> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new CreateColumn(project), cancellationToken))
            .ToHttpResult(http, column => Results.Created((string?)null, column));

    private static async Task<IResult> UpdateAsync(
        string project,
        Guid columnId,
        ColumnChanges changes,
        ICommandHandler<UpdateColumn, BoardColumn> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new UpdateColumn(project, columnId, changes), cancellationToken))
            .ToHttpResult(http, Results.Ok);

    private static async Task<IResult> MoveAsync(
        string project,
        Guid columnId,
        MoveColumnBody body,
        ICommandHandler<MoveColumn, BoardColumn> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new MoveColumn(project, columnId, body.After, body.Before), cancellationToken))
            .ToHttpResult(http, Results.Ok);

    private static async Task<IResult> SetSortModeAsync(
        string project,
        Guid columnId,
        SortModeBody body,
        ICommandHandler<SetSortMode, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new SetSortMode(project, columnId, body.Mode), cancellationToken))
            .ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> DeleteAsync(
        string project,
        Guid columnId,
        ICommandHandler<DeleteColumn, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeleteColumn(project, columnId), cancellationToken))
            .ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> RestoreAsync(
        string project,
        Guid columnId,
        ICommandHandler<RestoreColumn, BoardColumn> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new RestoreColumn(project, columnId), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> PurgeAsync(
        string project,
        Guid columnId,
        ICommandHandler<PurgeColumn, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new PurgeColumn(project, columnId), cancellationToken))
            .ToHttpResult(http, _ => Results.NoContent());
}

/// <summary>Where a column goes: after one column, or else before another.</summary>
/// <param name="After">The column it goes right after.</param>
/// <param name="Before">The column it goes right before, used when <paramref name="After"/> isn't given or is gone.</param>
internal sealed record MoveColumnBody(Guid? After, Guid? Before);

/// <summary>A column's sort mode for you (requirements §8.4).</summary>
/// <param name="Mode">How you see the column's tasks from now on; manual is the order every member shares.</param>
internal sealed record SortModeBody(SortMode Mode);
