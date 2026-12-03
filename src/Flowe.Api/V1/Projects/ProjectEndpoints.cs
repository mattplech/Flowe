// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Projects;
using Flowe.Application.Projects.CheckProjectKey;
using Flowe.Application.Projects.CreateProject;
using Flowe.Application.Projects.ListOwnProjects;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Projects;

/// <summary>Projects and their keys (requirements §7.1, §13.8).</summary>
internal static class ProjectEndpoints
{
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
}
