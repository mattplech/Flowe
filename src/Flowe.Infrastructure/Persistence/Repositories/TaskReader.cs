// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Tasks;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class TaskReader(FloweDbContext db, UnitOfWork unitOfWork) : ITaskReader
{
    public async Task<TaskDetail?> FindAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken)
    {
        // Inside a command, the task is read in the command's transaction, after its change.
        await unitOfWork.EnsureTransactionAsync(cancellationToken);

        var tasks = db.Tasks.AsNoTracking().Where(row => row.ProjectId == projectId);
        tasks = task.Id is { } id ? tasks.Where(row => row.Id == id)
            : task.Key is { } key ? tasks.Where(row => row.Number == key.Number)
            : tasks.Where(_ => false);

        var found = await (
            from row in tasks
            join project in db.Projects.AsNoTracking() on row.ProjectId equals project.Id
            join creator in db.Users.AsNoTracking() on row.CreatedBy equals creator.Id
            select new { Task = row, project.Key, creator.Id, creator.Username, creator.DisplayName })
            .SingleOrDefaultAsync(cancellationToken);
        if (found is null)
        {
            return null;
        }

        var item = found.Task;
        var assignees = await (
            from assignee in db.TaskAssignees.AsNoTracking()
            where assignee.TaskId == item.Id
            join user in db.Users.AsNoTracking() on assignee.UserId equals user.Id
            orderby assignee.AssignedAt, user.Id
            select new { user.Id, user.Username, user.DisplayName, user.AvatarFileId, user.AvatarThumbnailFileId })
            .ToListAsync(cancellationToken);

        // Tags in the trash are hidden from tasks (requirements §8.6): the query filter leaves them out of the join.
        var tags = await (
            from row in db.TaskTags.AsNoTracking()
            where row.TaskId == item.Id
            join tag in db.Tags.AsNoTracking() on row.TagId equals tag.Id
            orderby row.AddedAt, tag.Id
            select tag)
            .ToListAsync(cancellationToken);
        return new TaskDetail(
            item.Id,
            KeyOf(found.Key, item.Number),
            item.ColumnId,
            item.OrderKey.Value,
            item.Title.Value,
            item.Description.Value,
            item.DescriptionPreview,
            item.Priority.ToContract(),
            item.DueAt,
            item.CreatedAt,
            new UserSummary(found.Id, found.Username.Value, found.DisplayName.Value),
            item.UpdatedAt,
            item.CompletedAt,
            [.. assignees.Select(user => MemberReader.PersonOf(user.Id, user.Username, user.DisplayName, user.AvatarFileId, user.AvatarThumbnailFileId))],
            [.. tags.Select(TagReader.ToSummary)],
            item.Version,
            item.Revision);
    }

    /// <summary>The summaries of every task on a project's board, in manual order within each column.</summary>
    public static async Task<IReadOnlyList<TaskSummary>> ListSummariesAsync(FloweDbContext db, Guid projectId, ProjectKey key, CancellationToken cancellationToken)
    {
        var tasks = await db.Tasks.AsNoTracking()
            .Where(task => task.ProjectId == projectId)
            .OrderBy(task => task.ColumnId)
            .ThenBy(task => task.OrderKey)
            .Select(task => new
            {
                task.Id,
                task.Number,
                task.ColumnId,
                task.OrderKey,
                task.Title,
                task.DescriptionPreview,
                task.Priority,
                task.DueAt,
                task.CreatedAt,
                task.UpdatedAt,
                task.CompletedAt,
                task.Revision,
            })
            .ToListAsync(cancellationToken);
        var assignees = (await db.TaskAssignees.AsNoTracking()
                .Where(assignee => db.Tasks.Any(task => task.Id == assignee.TaskId && task.ProjectId == projectId))
                .OrderBy(assignee => assignee.AssignedAt)
                .ThenBy(assignee => assignee.UserId)
                .Select(assignee => new { assignee.TaskId, assignee.UserId })
                .ToListAsync(cancellationToken))
            .ToLookup(assignee => assignee.TaskId, assignee => assignee.UserId);
        var tags = (await (
                from row in db.TaskTags.AsNoTracking()
                join tag in db.Tags.AsNoTracking() on row.TagId equals tag.Id
                where tag.ProjectId == projectId
                orderby row.AddedAt, row.TagId
                select new { row.TaskId, row.TagId })
                .ToListAsync(cancellationToken))
            .ToLookup(row => row.TaskId, row => row.TagId);
        return
        [
            .. tasks.Select(task => new TaskSummary(
                task.Id,
                KeyOf(key, task.Number),
                task.ColumnId,
                task.OrderKey.Value,
                task.Title.Value,
                task.DescriptionPreview,
                task.Priority.ToContract(),
                task.DueAt,
                task.CreatedAt,
                task.UpdatedAt,
                task.CompletedAt,
                [.. assignees[task.Id]],
                [.. tags[task.Id]],
                task.Revision)),
        ];
    }

    private static string KeyOf(ProjectKey project, long number) => TaskKey.Of(project, number).Value;
}
