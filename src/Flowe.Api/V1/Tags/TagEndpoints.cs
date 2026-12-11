// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Tags;
using Flowe.Application.Tags.CreateTag;
using Flowe.Application.Tags.DeleteTag;
using Flowe.Application.Tags.ListTags;
using Flowe.Application.Tags.UpdateTag;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Tags;

/// <summary>The tags of a project's tasks (requirements §8.6). Tags are addressed by ID, within their project.</summary>
internal static class TagEndpoints
{
    public static void MapTagEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/projects/{project}/tags").WithTags("Tags");

        group.MapGet("", ListAsync)
            .WithName("ListTags")
            .WithSummary("The tags of the project's tasks, in the order they were created.")
            .Produces<IReadOnlyList<TagSummary>>()
            .ProducesErrors(401, 403, 404, 409, 429);

        group.MapPost("", CreateAsync)
            .WithName("CreateTag")
            .WithSummary("Creates a tag for the project's tasks. Names are unique within the project regardless of letter case.")
            .Produces<TagSummary>(StatusCodes.Status201Created)
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapPatch("/{tagId:guid}", UpdateAsync)
            .WithName("UpdateTag")
            .WithSummary("Renames or recolors a tag; a field left out stays as it is.")
            .WithDescription("With version, an edit of a tag changed since is refused with 409 concurrency.conflict, whose current field holds the tag as it is now.")
            .Produces<TagSummary>()
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapDelete("/{tagId:guid}", DeleteAsync)
            .WithName("DeleteTag")
            .WithSummary("Deletes a tag for good, which removes it from every task.")
            .WithDescription("Available in the browser only, until deleted tags go to the trash.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);
    }

    private static async Task<IResult> ListAsync(
        string project,
        IQueryHandler<ListTags, IReadOnlyList<TagSummary>> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListTags(project), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> CreateAsync(
        string project,
        NewTag tag,
        ICommandHandler<CreateTag, TagSummary> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new CreateTag(project, tag), cancellationToken))
            .ToHttpResult(http, created => Results.Created((string?)null, created));

    private static async Task<IResult> UpdateAsync(
        string project,
        Guid tagId,
        TagChanges changes,
        ICommandHandler<UpdateTag, TagSummary> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new UpdateTag(project, tagId, changes), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> DeleteAsync(
        string project,
        Guid tagId,
        ICommandHandler<DeleteTag, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeleteTag(project, tagId), cancellationToken)).ToHttpResult(http, _ => Results.NoContent());
}
