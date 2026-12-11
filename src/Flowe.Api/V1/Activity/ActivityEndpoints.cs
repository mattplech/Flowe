// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Logs;
using Flowe.Application.Logs.GetTaskHistory;
using Flowe.Application.Logs.ListActivity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Activity;

/// <summary>
/// A project's activity log and a task's history (requirements §10.1), for users with
/// ViewActivityLog. Both are paginated, newest first (requirements §11).
/// </summary>
internal static class ActivityEndpoints
{
    private const string Paging =
        "Returns `{ items, nextCursor }`: pass `nextCursor` as `cursor` for the next, older page; it is left out after the last page. " +
        "`limit` is 50 when left out, at most 200. Rate-limited per user: 60 log queries a minute by default.";

    private static readonly string GroupNames =
        string.Join(", ", Enum.GetNames<ActivityGroup>().Select(name => $"`{JsonNamingPolicy.CamelCase.ConvertName(name)}`"));

    public static void MapActivityEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/projects/{project}/activity", ListAsync)
            .WithTags("Activity")
            .WithName("ListActivity")
            .WithSummary("The project's activity log, newest first; needs ViewActivityLog.")
            .WithDescription(
                $"Filters: `user`, the ID of the user who made the changes; `group`, a group of actions: {GroupNames}; " +
                $"`from` and `to`, days such as 2026-12-01 in your time zone, both included. {Paging}")
            .Produces<ActivityPage>()
            .ProducesErrors(400, 401, 403, 404, 409, 429);

        api.MapGet("/tasks/{task}/history", HistoryAsync)
            .WithTags("Activity")
            .WithName("GetTaskHistory")
            .WithSummary("The task's history, newest first, with the number of its entries; needs ViewActivityLog.")
            .WithDescription(Paging)
            .Produces<TaskHistoryPage>()
            .ProducesErrors(400, 401, 403, 404, 409, 429);
    }

    private static async Task<IResult> ListAsync(
        string project,
        Guid? user,
        string? group,
        DateOnly? from,
        DateOnly? to,
        string? cursor,
        int? limit,
        IQueryHandler<ListActivity, ActivityPage> handler,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        // Named as the API names enumerations, which ASP.NET Core's own binding wouldn't accept.
        ActivityGroup? parsedGroup = null;
        if (group is not null)
        {
            if (!Enum.TryParse<ActivityGroup>(group, ignoreCase: true, out var named) || !Enum.IsDefined(named) || int.TryParse(group, out _))
            {
                return ApiResults.Problem(Errors.Validation("group", new FieldError("invalid", $"One of {GroupNames}.")), http);
            }

            parsedGroup = named;
        }

        return (await handler.HandleAsync(new ListActivity(project, user, parsedGroup, from, to, cursor, limit), cancellationToken))
            .ToHttpResult(http, Results.Ok);
    }

    private static async Task<IResult> HistoryAsync(
        string task,
        string? cursor,
        int? limit,
        IQueryHandler<GetTaskHistory, TaskHistoryPage> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetTaskHistory(task, cursor, limit), cancellationToken)).ToHttpResult(http, Results.Ok);
}
