// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;
using Flowe.Application.Projects.CheckProjectKey;
using Flowe.Application.Projects.CreateProject;
using Flowe.Application.Projects.CreateProjectTag;
using Flowe.Application.Projects.DeleteProject;
using Flowe.Application.Projects.DeleteProjectTag;
using Flowe.Application.Projects.GetProject;
using Flowe.Application.Projects.ListOwnProjects;
using Flowe.Application.Projects.RecordProjectOpened;
using Flowe.Application.Projects.SetFavorite;
using Flowe.Application.Projects.TransferOwnership;
using Flowe.Application.Projects.UpdateProject;
using Flowe.Application.Projects.UpdateProjectTag;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Projects;

/// <summary>Projects, their keys, settings and ownership (requirements §7.1, §13.8).</summary>
internal static class ProjectEndpoints
{
    private const string BrowserOnly = "Available in the browser only (requirements §6.10).";

    public static void MapProjectEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("").WithTags("Projects");

        group.MapGet("/projects", ListAsync)
            .WithName("ListProjects")
            .WithSummary("Every project the signed-in user is a member of, most recently changed first.")
            .Produces<IReadOnlyList<ProjectSummary>>()
            .ProducesErrors(401, 403, 409, 429);

        group.MapPost("/projects", CreateAsync)
            .WithName("CreateProject")
            .WithSummary("Creates a project owned by the signed-in user, with the columns To Do, In Progress and Done.")
            .WithDescription("Without a key, the first free key the name yields is used.")
            .Produces<ProjectSummary>(StatusCodes.Status201Created)
            .ProducesErrors(400, 401, 403, 409, 429, 503);

        group.MapGet("/project-keys/availability", CheckKeyAsync)
            .WithName("CheckProjectKey")
            .WithSummary("Whether a project key is free; or, given a project name instead, the first free key it yields.")
            .WithDescription("Rate-limited per user: 30 checks a minute and 300 a day by default.")
            .Produces<ProjectKeyCheck>()
            .ProducesErrors(400, 401, 403, 409, 429);

        group.MapGet("/projects/{project}", GetAsync)
            .WithName("GetProject")
            .WithSummary("A project as Project details shows it, with your permissions in it.")
            .Produces<ProjectDetails>()
            .ProducesErrors(401, 403, 404, 409, 429);

        group.MapPatch("/projects/{project}", UpdateAsync)
            .WithName("UpdateProject")
            .WithSummary("Changes the project's name, description or color; a field left out stays as it is. The key never changes.")
            .WithDescription("With version, an edit of a project changed since is refused with 409 concurrency.conflict, whose current field holds the project as it is now.")
            .Produces<ProjectDetails>()
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapPost("/projects/{project}/project-tags", CreateTagAsync)
            .WithName("CreateProjectTag")
            .WithSummary("Adds a project tag, a label on the project itself. Names are unique among the project's tags regardless of letter case.")
            .Produces<ProjectTagSummary>(StatusCodes.Status201Created)
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapPatch("/projects/{project}/project-tags/{tagId:guid}", UpdateTagAsync)
            .WithName("UpdateProjectTag")
            .WithSummary("Renames or recolors a project tag; a field left out stays as it is.")
            .WithDescription("With version, an edit of a project tag changed since is refused with 409 concurrency.conflict, whose current field holds the project tag as it is now.")
            .Produces<ProjectTagSummary>()
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapDelete("/projects/{project}/project-tags/{tagId:guid}", DeleteTagAsync)
            .WithName("DeleteProjectTag")
            .WithSummary("Deletes a project tag for good; one that is already gone changes nothing.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        group.MapPut("/projects/{project}/favorite", AddFavoriteAsync)
            .WithName("AddFavorite")
            .WithSummary("Marks the project as one of your favorites, which come first in the navigation menu.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        group.MapDelete("/projects/{project}/favorite", RemoveFavoriteAsync)
            .WithName("RemoveFavorite")
            .WithSummary("Removes the project from your favorites.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        group.MapPost("/projects/{project}/opened", RecordOpenedAsync)
            .WithName("RecordProjectOpened")
            .WithSummary("Records that you opened the project's board, for the recent projects of the home page.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        group.MapPost("/projects/{project}/ownership", TransferOwnershipAsync)
            .WithName("TransferOwnership")
            .WithSummary("Makes another member the Owner; you become an Admin.")
            .WithDescription($"Needs a recent re-authentication. {BrowserOnly}")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapDelete("/projects/{project}", DeleteAsync)
            .WithName("DeleteProject")
            .WithSummary("Deletes the project for good, with all its content and its activity log. Its key is never used again.")
            .WithDescription($"Needs a recent re-authentication. {BrowserOnly}")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 409, 429, 503);
    }

    private static async Task<IResult> ListAsync(
        IQueryHandler<ListOwnProjects, IReadOnlyList<ProjectSummary>> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new ListOwnProjects(), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> CreateAsync(
        CreateProject request,
        ICommandHandler<CreateProject, ProjectSummary> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request, cancellationToken))
            .ToHttpResult(http, project => Results.Created($"{http.Request.PathBase}/api/v1/projects/{project.Key}", project));

    private static async Task<IResult> CheckKeyAsync(
        string? key,
        string? name,
        IQueryHandler<CheckProjectKey, ProjectKeyCheck> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new CheckProjectKey(key, name), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> GetAsync(
        string project,
        IQueryHandler<GetProject, ProjectDetails> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetProject(project), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> UpdateAsync(
        string project,
        ProjectChanges changes,
        ICommandHandler<UpdateProject, ProjectDetails> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new UpdateProject(project, changes), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> CreateTagAsync(
        string project,
        NewProjectTagInput tag,
        ICommandHandler<CreateProjectTag, ProjectTagSummary> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new CreateProjectTag(project, tag), cancellationToken))
            .ToHttpResult(http, created => Results.Created((string?)null, created));

    private static async Task<IResult> UpdateTagAsync(
        string project,
        Guid tagId,
        ProjectTagChanges changes,
        ICommandHandler<UpdateProjectTag, ProjectTagSummary> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new UpdateProjectTag(project, tagId, changes), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> DeleteTagAsync(
        string project,
        Guid tagId,
        ICommandHandler<DeleteProjectTag, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeleteProjectTag(project, tagId), cancellationToken)).ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> AddFavoriteAsync(
        string project,
        ICommandHandler<SetFavorite, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new SetFavorite(project, Favorite: true), cancellationToken))
            .ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> RemoveFavoriteAsync(
        string project,
        ICommandHandler<SetFavorite, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new SetFavorite(project, Favorite: false), cancellationToken))
            .ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> RecordOpenedAsync(
        string project,
        ICommandHandler<RecordProjectOpened, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new RecordProjectOpened(project), cancellationToken))
            .ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> TransferOwnershipAsync(
        string project,
        OwnershipTransfer transfer,
        ICommandHandler<TransferOwnership, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new TransferOwnership(project, transfer), cancellationToken))
            .ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> DeleteAsync(
        string project,
        ICommandHandler<DeleteProject, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeleteProject(project), cancellationToken))
            .ToHttpResult(http, _ => Results.NoContent());
}
