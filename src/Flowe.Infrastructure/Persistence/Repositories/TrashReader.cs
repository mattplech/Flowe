// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Trash;
using Flowe.Domain.Common;
using Flowe.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

/// <summary>
/// Reads a project's trash (requirements §8.8). Every query switches the soft-delete filter off and
/// applies the trash's visibility rules itself (architecture: Soft delete, trash and archive).
/// </summary>
internal sealed class TrashReader(FloweDbContext db) : ITrashReader
{
    public async Task<TrashContents> GetAsync(Guid projectId, TrashVisibility visibility, CancellationToken cancellationToken)
    {
        var projectKey = await db.Projects.AsNoTracking()
            .Where(project => project.Id == projectId)
            .Select(project => project.Key)
            .SingleAsync(cancellationToken);
        var columns = await db.Columns.IgnoreQueryFilters([SoftDelete.Filter]).AsNoTracking()
            .Where(column => column.ProjectId == projectId)
            .OrderBy(column => column.OrderKey)
            .ToListAsync(cancellationToken);
        List<Guid> trashedColumnIds = [.. columns.Where(column => column.IsInTrash).Select(column => column.Id)];

        // Tasks in the trash on their own, in columns on the board (DeleteTask), and every task in
        // a column in the trash (ManageColumns).
        var tasks = await db.Tasks.IgnoreQueryFilters([SoftDelete.Filter]).AsNoTracking()
            .Where(task => task.ProjectId == projectId
                && ((visibility.Tasks && task.DeletedAt != null && !trashedColumnIds.Contains(task.ColumnId))
                    || (visibility.Columns && trashedColumnIds.Contains(task.ColumnId))))
            .OrderBy(task => task.ColumnId)
            .ThenBy(task => task.OrderKey)
            .ToListAsync(cancellationToken);
        List<Guid> taskIds = [.. tasks.Select(task => task.Id)];
        var assignees = (await db.TaskAssignees.AsNoTracking()
                .Where(assignee => taskIds.Contains(assignee.TaskId))
                .OrderBy(assignee => assignee.AssignedAt)
                .ThenBy(assignee => assignee.UserId)
                .Select(assignee => new { assignee.TaskId, assignee.UserId })
                .ToListAsync(cancellationToken))
            .ToLookup(assignee => assignee.TaskId, assignee => assignee.UserId);

        // A task's tags in the trash show struck through on its card (requirements §8.8).
        var taskTags = (await (
                from row in db.TaskTags.AsNoTracking()
                where taskIds.Contains(row.TaskId)
                join tag in db.Tags.IgnoreQueryFilters([SoftDelete.Filter]).AsNoTracking() on row.TagId equals tag.Id
                orderby row.AddedAt, row.TagId
                select new { row.TaskId, Tag = tag })
                .ToListAsync(cancellationToken))
            .ToLookup(row => row.TaskId, row => new TrashTaskTag(row.Tag.Id, row.Tag.Name.Value, row.Tag.Color.ToContract(), row.Tag.IsInTrash));

        var tags = visibility.Tags
            ? await db.Tags.IgnoreQueryFilters([SoftDelete.Filter]).AsNoTracking()
                .Where(tag => tag.ProjectId == projectId && tag.DeletedAt != null)
                .OrderBy(tag => tag.CreatedAt)
                .ThenBy(tag => tag.Id)
                .Select(tag => new { Tag = tag, TaskCount = db.TaskTags.Count(row => row.TagId == tag.Id) })
                .ToListAsync(cancellationToken)
            : [];

        HashSet<Guid> deleters =
        [
            .. columns.Where(column => column.IsInTrash).Select(column => column.DeletedBy!.Value),
            .. tasks.Where(task => task.IsInTrash).Select(task => task.DeletedBy!.Value),
            .. tags.Select(tag => tag.Tag.DeletedBy!.Value),
        ];
        var people = (await db.Users.AsNoTracking()
                .Where(user => deleters.Contains(user.Id))
                .Select(user => new { user.Id, user.Username, user.DisplayName, user.AvatarFileId, user.AvatarThumbnailFileId })
                .ToListAsync(cancellationToken))
            .ToDictionary(
                user => user.Id,
                user => MemberReader.PersonOf(user.Id, user.Username, user.DisplayName, user.AvatarFileId, user.AvatarThumbnailFileId));
        Deletion DeletionOf(Guid? by, DateTimeOffset? at) =>
            new(people[by!.Value], at!.Value, TrashRetention.PurgeAt(at.Value));

        var tasksByColumn = tasks.ToLookup(task => task.ColumnId);
        List<TrashColumn> trashColumns = [];
        foreach (var column in columns)
        {
            var columnTasks = tasksByColumn[column.Id].ToList();
            if (column.IsInTrash ? !visibility.Columns : columnTasks.Count == 0)
            {
                continue;
            }

            var columnDeletion = column.IsInTrash ? DeletionOf(column.DeletedBy, column.DeletedAt) : null;
            trashColumns.Add(new TrashColumn(
                column.Id,
                column.Name.Value,
                column.Color.ToContract(),
                column.IsDone,
                columnDeletion,
                [
                    .. columnTasks.Select(task => new TrashTask(
                        task.Id,
                        TaskKey.Of(projectKey, task.Number).Value,
                        task.ColumnId,
                        task.Title.Value,
                        task.DescriptionPreview,
                        task.Priority.ToContract(),
                        task.DueAt,
                        task.UpdatedAt,
                        task.CompletedAt,
                        [.. assignees[task.Id]],
                        [.. taskTags[task.Id]],
                        task.IsInTrash ? DeletionOf(task.DeletedBy, task.DeletedAt) : columnDeletion!,
                        !task.IsInTrash)),
                ]));
        }

        return new TrashContents(
            trashColumns,
            [
                .. tags.Select(row => new TrashTag(
                    row.Tag.Id,
                    row.Tag.Name.Value,
                    row.Tag.Color.ToContract(),
                    DeletionOf(row.Tag.DeletedBy, row.Tag.DeletedAt),
                    row.TaskCount)),
            ]);
    }
}
