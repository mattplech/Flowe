// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Tasks;
using Flowe.Application.Tasks.AddTaskAssignee;
using Flowe.Application.Tasks.AddTaskTag;
using Flowe.Application.Tasks.CreateTask;
using Flowe.Application.Tasks.DeleteTask;
using Flowe.Application.Tasks.GetTask;
using Flowe.Application.Tasks.MoveTask;
using Flowe.Application.Tasks.RemoveTaskAssignee;
using Flowe.Application.Tasks.RemoveTaskTag;
using Flowe.Application.Tasks.RestoreTask;
using Flowe.Application.Tasks.UpdateTask;
using Flowe.Application.Trash.PurgeTask;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Tasks;

/// <summary>Tasks (requirements §8.3). A task is addressed by its task key, such as <c>WEB-42</c>, or its ID.</summary>
internal static class TaskEndpoints
{
    public static void MapTaskEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("").WithTags("Tasks");

        group.MapPost("/projects/{project}/tasks", CreateAsync)
            .WithName("CreateTask")
            .WithSummary("Creates a task at the top of a column; only the title is required.")
            .WithDescription("A task created in the done column is completed at once. Without an offset, dueAt is read in the user's time zone.")
            .Produces<TaskDetail>(StatusCodes.Status201Created)
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapGet("/tasks/{task}", GetAsync)
            .WithName("GetTask")
            .WithSummary("A task with all its fields.")
            .WithDescription("The task is named by its task key, such as WEB-42, or its ID.")
            .Produces<TaskDetail>()
            .ProducesErrors(401, 403, 404, 409, 429);

        group.MapPatch("/tasks/{task}", UpdateAsync)
            .WithName("UpdateTask")
            .WithSummary("Edits a task's title, description, priority and due date; a field left out stays as it is.")
            .WithDescription("dueAt: null clears the due date. With version, an edit of a task changed since is refused with 409 concurrency.conflict, whose current field holds the task as it is now.")
            .Produces<TaskDetail>()
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapPost("/tasks/{task}/move", MoveAsync)
            .WithName("MoveTask")
            .WithSummary("Moves a task right after another task of a column, or right before another, or to the bottom of the column.")
            .WithDescription("The column may be the task's own. A neighbour that isn't in the column is ignored. Moving into or out of the done column sets or clears completedAt. Moves never conflict with edits.")
            .Produces<TaskSummary>()
            .ProducesErrors(400, 401, 403, 404, 429, 503);

        group.MapDelete("/tasks/{task}", DeleteAsync)
            .WithName("DeleteTask")
            .WithSummary("Moves a task to the project's trash, from which it can be restored for 30 days.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 429, 503);

        group.MapPost("/tasks/{task}/restore", RestoreAsync)
            .WithName("RestoreTask")
            .WithSummary("Takes a task out of the trash: back to its own place, or to the bottom of another column on the board.")
            .WithDescription("Without a columnId, the task returns to its own column, which is refused with 409 task.column_in_trash while that column is in the trash too. Restoring to another column counts as a move from its own column there. Restoring a task that is on the board changes nothing.")
            .Produces<TaskSummary>()
            .ProducesErrors(400, 401, 403, 404, 409, 429, 503);

        group.MapDelete("/tasks/{task}/trash", PurgeAsync)
            .WithName("PurgeTask")
            .WithSummary("Deletes a task in the trash permanently.")
            .WithDescription("Available in the browser only.")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesErrors(401, 403, 404, 429, 503);

        group.MapPut("/tasks/{task}/assignees/{userId:guid}", AddAssigneeAsync)
            .WithName("AddTaskAssignee")
            .WithSummary("Assigns a member whose role lets them edit tasks; assigning someone already assigned changes nothing.")
            .Produces<TaskDetail>()
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        group.MapDelete("/tasks/{task}/assignees/{userId:guid}", RemoveAssigneeAsync)
            .WithName("RemoveTaskAssignee")
            .WithSummary("Unassigns someone from a task; someone who isn't assigned changes nothing.")
            .Produces<TaskDetail>()
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        group.MapPut("/tasks/{task}/tags/{tagId:guid}", AddTagAsync)
            .WithName("AddTaskTag")
            .WithSummary("Adds one of the project's tags to a task; adding a tag the task already has changes nothing.")
            .Produces<TaskDetail>()
            .ProducesErrors(401, 403, 404, 409, 429, 503);

        group.MapDelete("/tasks/{task}/tags/{tagId:guid}", RemoveTagAsync)
            .WithName("RemoveTaskTag")
            .WithSummary("Removes a tag from a task; a tag the task doesn't have changes nothing.")
            .Produces<TaskDetail>()
            .ProducesErrors(401, 403, 404, 409, 429, 503);
    }

    private static async Task<IResult> CreateAsync(
        string project,
        NewTask task,
        ICommandHandler<CreateTask, TaskDetail> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new CreateTask(project, task), cancellationToken))
            .ToHttpResult(http, created => Results.Created($"{ApiPaths.Version1}/tasks/{created.Key}", created));

    private static async Task<IResult> GetAsync(
        string task,
        IQueryHandler<GetTask, TaskDetail> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new GetTask(task), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> UpdateAsync(
        string task,
        TaskChanges changes,
        ICommandHandler<UpdateTask, TaskDetail> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new UpdateTask(task, changes), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> MoveAsync(
        string task,
        TaskMoveTarget target,
        ICommandHandler<MoveTask, TaskSummary> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new MoveTask(task, target), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> AddAssigneeAsync(
        string task,
        Guid userId,
        ICommandHandler<AddTaskAssignee, TaskDetail> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new AddTaskAssignee(task, userId), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> RemoveAssigneeAsync(
        string task,
        Guid userId,
        ICommandHandler<RemoveTaskAssignee, TaskDetail> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new RemoveTaskAssignee(task, userId), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> AddTagAsync(
        string task,
        Guid tagId,
        ICommandHandler<AddTaskTag, TaskDetail> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new AddTaskTag(task, tagId), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> RemoveTagAsync(
        string task,
        Guid tagId,
        ICommandHandler<RemoveTaskTag, TaskDetail> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new RemoveTaskTag(task, tagId), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> DeleteAsync(
        string task,
        ICommandHandler<DeleteTask, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new DeleteTask(task), cancellationToken)).ToHttpResult(http, _ => Results.NoContent());

    private static async Task<IResult> RestoreAsync(
        string task,
        TaskRestoreTarget? target,
        ICommandHandler<RestoreTask, TaskSummary> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new RestoreTask(task, target), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> PurgeAsync(
        string task,
        ICommandHandler<PurgeTask, Unit> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new PurgeTask(task), cancellationToken)).ToHttpResult(http, _ => Results.NoContent());
}
