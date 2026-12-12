// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Trash;
using Flowe.Domain.Columns;
using Flowe.Domain.Tags;
using Flowe.Domain.Tasks;
using Flowe.Infrastructure.Persistence.Locking;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class TrashRepository(FloweDbContext db, UnitOfWork unitOfWork) : ITrashRepository
{
    public async Task<PurgedTrash> PurgeAsync(TrashSelection selection, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var projectId = selection.ProjectId;
        var before = selection.DeletedBefore;

        // The lock order is column → tag → task (architecture: Concurrency): the columns are locked
        // first, the tags and tasks deleted next, and the columns, already locked, last.
        var columns = selection.Columns
            ? await db.Columns.IgnoreQueryFilters([SoftDelete.Filter])
                .Where(column => column.DeletedAt != null
                    && (projectId == null || column.ProjectId == projectId)
                    && (before == null || column.DeletedAt < before))
                .OrderBy(column => column.Id)
                .ForNoKeyUpdate(LockLevel.Column)
                .Select(column => new { column.Id, column.ProjectId, column.Name })
                .ToListAsync(cancellationToken)
            : [];
        List<Guid> columnIds = [.. columns.Select(column => column.Id)];

        // Deleting a tag removes its places on tasks through the foreign key, without locking the tasks.
        var tags = selection.Tags
            ? await db.Tags.IgnoreQueryFilters([SoftDelete.Filter])
                .Where(tag => tag.DeletedAt != null
                    && (projectId == null || tag.ProjectId == projectId)
                    && (before == null || tag.DeletedAt < before))
                .OrderBy(tag => tag.Id)
                .ForNoKeyUpdate(LockLevel.Tag)
                .Select(tag => new { tag.Id, tag.ProjectId, tag.Name })
                .ToListAsync(cancellationToken)
            : [];
        List<Guid> tagIds = [.. tags.Select(tag => tag.Id)];
        if (tagIds.Count > 0)
        {
            await db.Tags.IgnoreQueryFilters([SoftDelete.Filter]).Where(tag => tagIds.Contains(tag.Id)).ExecuteDeleteAsync(cancellationToken);
        }

        // Tasks in the trash on their own, outside the columns that go with all their tasks.
        var trashedTasks = db.Tasks.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(task => task.DeletedAt != null
                && (projectId == null || task.ProjectId == projectId)
                && (before == null || task.DeletedAt < before)
                && !columnIds.Contains(task.ColumnId));
        if (!selection.TasksInDeletedColumns)
        {
            trashedTasks = trashedTasks.Where(task => db.Columns.Any(column => column.Id == task.ColumnId));
        }

        var tasks = selection.Tasks
            ? await trashedTasks
                .OrderBy(task => task.Id)
                .ForNoKeyUpdate(LockLevel.Task)
                .Select(task => new { task.Id, task.ProjectId, task.Number, task.Title })
                .ToListAsync(cancellationToken)
            : [];
        List<Guid> taskIds = [.. tasks.Select(task => task.Id)];
        if (taskIds.Count > 0 || columnIds.Count > 0)
        {
            // The statement locks the rows it deletes; the lock order is checked as for a locking query.
            db.LockOrder.Enter(LockLevel.Task);
            await db.Tasks.IgnoreQueryFilters([SoftDelete.Filter])
                .Where(task => taskIds.Contains(task.Id) || columnIds.Contains(task.ColumnId))
                .ExecuteDeleteAsync(cancellationToken);
        }

        if (columnIds.Count > 0)
        {
            // Already locked above, and empty of tasks now, so this takes no new lock.
            await db.Columns.IgnoreQueryFilters([SoftDelete.Filter]).Where(column => columnIds.Contains(column.Id)).ExecuteDeleteAsync(cancellationToken);
        }

        List<Guid> projectIds = [.. tasks.Select(task => task.ProjectId).Distinct()];
        var projectKeys = await db.Projects.AsNoTracking()
            .Where(project => projectIds.Contains(project.Id))
            .Select(project => new { project.Id, project.Key })
            .ToDictionaryAsync(project => project.Id, project => project.Key, cancellationToken);
        return new PurgedTrash(
            [.. columns.Select(column => new ColumnPurged(column.ProjectId, column.Id, column.Name.Value))],
            [.. tasks.Select(task => new TaskPurged(task.ProjectId, task.Id, TaskKey.Of(projectKeys[task.ProjectId], task.Number).Value, task.Title.Value))],
            [.. tags.Select(tag => new TagPurged(tag.ProjectId, tag.Id, tag.Name.Value))]);
    }
}
