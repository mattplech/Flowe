// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Projects;
using Flowe.Application.Tags;
using Flowe.Domain.Common;
using Flowe.Domain.Ordering;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks.CreateTask;

internal sealed class CreateTaskHandler(
    IActorContext actorContext,
    ProjectAccessContext projectAccess,
    IProjectRepository projects,
    ITaskRepository tasks,
    ITagRepository tags,
    ITaskReader taskReader,
    TaskLimits limits,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<CreateTask, TaskDetail>, IHasPolicy
{
    public static OperationPolicy Policy { get; } =
        OperationPolicy.Project(ProjectPermission.CreateTask, OperationCategory.ProjectWork);

    public async Task<Result<TaskDetail>> HandleAsync(CreateTask command, CancellationToken cancellationToken)
    {
        var access = projectAccess.Access;
        var userId = actorContext.Actor?.UserId
            ?? throw new InvalidOperationException("Creating a task needs a signed-in user.");

        // Assignees' roles are read under a shared lock of the project, so none can change before
        // the task is saved; the project comes before the counter in the lock order.
        IReadOnlyList<Guid> assignees = [.. (command.Task.Assignees ?? []).Distinct()];
        var roles = await projects.LockMemberRolesAsync(access.ProjectId, assignees, cancellationToken);

        // The counter is locked first, then the column (architecture: Concurrency). The limit is
        // checked while the counter is locked, so two tasks created at once can't both pass it.
        var number = await tasks.TakeNextNumberAsync(access.ProjectId, cancellationToken);
        if (!limits.AllowsAnotherTask(await tasks.CountTowardLimitAsync(access.ProjectId, cancellationToken)))
        {
            return Errors.TaskLimitReached with
            {
                Message = string.Create(
                    CultureInfo.InvariantCulture,
                    $"This project has {limits.MaxTasksPerProject} tasks, the most allowed, counting those in the trash. Delete some to add more."),
            };
        }

        if (await tasks.LockColumnAsync(access.ProjectId, command.Task.ColumnId, cancellationToken) is not { } column)
        {
            return Errors.ColumnNotFound;
        }

        // The tags come after the column in the lock order, and are locked for share, so none is
        // deleted before the task is saved while other tasks get them too.
        IReadOnlyList<Guid> tagIds = [.. (command.Task.Tags ?? []).Distinct()];
        var lockedTags = await tags.LockForTasksAsync(access.ProjectId, tagIds, cancellationToken);
        if (lockedTags.Count != tagIds.Count)
        {
            return Errors.TagNotFound;
        }

        var now = timeProvider.GetUtcNow();
        var fields = new TaskFields(
            TaskTitle.Create(command.Task.Title),
            MarkdownText.Create(command.Task.Description, TaskItem.DescriptionMaxLength),
            command.Task.Priority?.ToDomain() ?? TaskPriority.Normal,
            command.Task.DueAt?.ToUniversalTime());
        var key = TaskKey.Of(ProjectKey.Create(access.ProjectKey), number);
        var task = TaskItem.Create(
            Guid.CreateVersion7(now),
            access.ProjectId,
            key,
            column.Column,
            OrderKey.Between(null, column.FirstOrderKey),
            fields,
            userId,
            now);
        foreach (var assignee in assignees)
        {
            var role = roles.TryGetValue(assignee, out var roleId) ? ProjectRole.ById(roleId) : null;
            if (task.Assign(key, assignee, role, now).Error is { } error)
            {
                return Errors.FromDomain(error);
            }
        }

        foreach (var tagId in tagIds)
        {
            if (task.AddTag(key, lockedTags.Single(tag => tag.Id == tagId), now).Error is { } error)
            {
                return Errors.FromDomain(error);
            }
        }

        tasks.Add(task);
        await unitOfWork.CommitAsync(cancellationToken);
        return await TaskResults.ReadAsync(taskReader, access.ProjectId, task.Id, cancellationToken);
    }
}
