// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Tasks;
using Flowe.Domain.Columns;
using Flowe.Domain.Tasks;
using Flowe.Infrastructure.Persistence.Locking;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class TaskRepository(FloweDbContext db, UnitOfWork unitOfWork) : ITaskRepository
{
    public async Task<long> TakeNextNumberAsync(Guid projectId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);

        // The update locks the counter row itself; the lock order is checked as for a locking query.
        db.LockOrder.Enter(LockLevel.TaskCounter);
        var numbers = await db.Database
            .SqlQuery<long>($"""
                UPDATE project_task_counters SET last_number = last_number + 1
                WHERE project_id = {projectId}
                RETURNING last_number AS "Value"
                """)
            .ToListAsync(cancellationToken);
        return numbers.Count == 1
            ? numbers[0]
            : throw new InvalidOperationException("Every project has a task counter, created with it.");
    }

    // Archived tasks will be left out here once the archive exists (requirements §8.9).
    public Task<int> CountTowardLimitAsync(Guid projectId, CancellationToken cancellationToken) =>
        db.Tasks.IgnoreQueryFilters([SoftDelete.Filter]).CountAsync(task => task.ProjectId == projectId, cancellationToken);

    public async Task<ColumnForNewTask?> LockColumnAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        var columns = await db.Columns.Where(column => column.Id == columnId && column.ProjectId == projectId)
            .ForNoKeyUpdate(LockLevel.Column)
            .Select(column => new { column.Id, column.IsDone, column.Name })
            .ToListAsync(cancellationToken);
        if (columns.Count != 1)
        {
            return null;
        }

        // Places of tasks in the trash and the archive stay reserved (architecture: Ordering algorithm).
        var first = await db.Tasks.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(task => task.ColumnId == columnId)
            .OrderBy(task => task.OrderKey)
            .Select(task => task.OrderKey)
            .FirstOrDefaultAsync(cancellationToken);
        return new ColumnForNewTask(new TaskColumn(columns[0].Id, columns[0].IsDone, columns[0].Name.Value), first);
    }

    public async Task<TaskItem?> GetForEditAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await Find(projectId, task)
            .ForNoKeyUpdate(LockLevel.Task)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<TaskItem?> GetForDeleteAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);

        // The column is found through the task in a subquery, whose rows the clause doesn't lock.
        // Should the task move in between, the task's own lock still makes deleting it safe: until
        // the trash, deleting removes the row, whichever column holds it.
        var tasks = Find(projectId, task);
        await db.Columns.Where(column => tasks.Select(row => row.ColumnId).Contains(column.Id))
            .ForNoKeyUpdate(LockLevel.Column)
            .Select(column => column.Id)
            .ToListAsync(cancellationToken);
        return await Find(projectId, task)
            .ForNoKeyUpdate(LockLevel.Task)
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<TaskForMove?> GetForMoveAsync(
        Guid projectId,
        TaskLocator task,
        Guid targetColumnId,
        CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);

        // Both columns are locked in one query, in ID order, the task's own found through it in a
        // subquery, whose rows the clause doesn't lock. Should the task move between this query
        // and its own lock, its new column stays unlocked, which is safe: this move takes nothing
        // into that column, and a column being deleted waits for the task's lock.
        var tasks = Find(projectId, task);
        var columns = await db.Columns
            .Where(column => column.ProjectId == projectId
                && (column.Id == targetColumnId || tasks.Select(row => row.ColumnId).Contains(column.Id)))
            .OrderBy(column => column.Id)
            .ForNoKeyUpdate(LockLevel.Column)
            .Select(column => new { column.Id, column.IsDone, column.Name })
            .ToListAsync(cancellationToken);
        var moved = await Find(projectId, task)
            .ForNoKeyUpdate(LockLevel.Task)
            .SingleOrDefaultAsync(cancellationToken);
        if (moved is null)
        {
            return null;
        }

        // A task whose column is in the trash isn't on the board, so it can't be moved either.
        var source = columns.Find(column => column.Id == moved.ColumnId)
            ?? await db.Columns.Where(column => column.Id == moved.ColumnId)
                .Select(column => new { column.Id, column.IsDone, column.Name })
                .SingleOrDefaultAsync(cancellationToken);
        if (source is null)
        {
            return null;
        }

        var target = columns.Find(column => column.Id == targetColumnId);
        if (target is null)
        {
            return new TaskForMove(moved, ColumnOf(source.Id, source.IsDone, source.Name), null, []);
        }

        // Places of tasks in the trash and the archive stay reserved (architecture: Ordering algorithm).
        var places = await db.Tasks.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(row => row.ColumnId == targetColumnId)
            .OrderBy(row => row.OrderKey)
            .Select(row => new { row.Id, row.OrderKey })
            .ToListAsync(cancellationToken);
        return new TaskForMove(
            moved,
            ColumnOf(source.Id, source.IsDone, source.Name),
            ColumnOf(target.Id, target.IsDone, target.Name),
            [.. places.Select(place => new PlacedTask(place.Id, place.OrderKey))]);
    }

    public async Task<IReadOnlyList<TaskItem>> GetColumnForRebalanceAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        return await db.Tasks.IgnoreQueryFilters([SoftDelete.Filter])
            .Where(row => row.ProjectId == projectId && row.ColumnId == columnId)
            .OrderBy(row => row.Id)
            .ForNoKeyUpdate(LockLevel.Task)
            .ToListAsync(cancellationToken);
    }

    public async Task<TaskItem?> GetWithAssigneesAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken)
    {
        var found = await GetForEditAsync(projectId, task, cancellationToken);
        if (found is null)
        {
            return null;
        }

        await db.Entry(found).Collection(row => row.Assignees).Query().OrderBy(row => row.AssignedAt).LoadAsync(cancellationToken);
        found.AssigneesWereLoaded();
        return found;
    }

    public async Task<TaskItem?> GetWithTagsAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken)
    {
        var found = await GetForEditAsync(projectId, task, cancellationToken);
        if (found is null)
        {
            return null;
        }

        // Rows of tags in the trash too: they count toward the limit and come back with their tag.
        await db.Entry(found).Collection(row => row.Tags).Query().OrderBy(row => row.AddedAt).LoadAsync(cancellationToken);
        found.TagsWereLoaded();
        return found;
    }

    public async Task<IReadOnlyList<(Guid TaskId, long Number, string Title)>> UnassignEverywhereAsync(
        Guid projectId,
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);

        // Both statements lock the task rows they change; the lock order is checked as for a locking query.
        db.LockOrder.Enter(LockLevel.Task);
        var taskIds = await db.Database
            .SqlQuery<Guid>($"""
                DELETE FROM task_assignees AS assignee
                USING tasks AS task
                WHERE assignee.task_id = task.id AND task.project_id = {projectId} AND assignee.user_id = {userId}
                RETURNING assignee.task_id AS "Value"
                """)
            .ToListAsync(cancellationToken);
        if (taskIds.Count == 0)
        {
            return [];
        }

        // Losing an assignee changes the task (requirements §8.3), in the trash too.
        var changed = db.Tasks.IgnoreQueryFilters([SoftDelete.Filter]).Where(row => taskIds.Contains(row.Id));
        await changed.ExecuteUpdateAsync(
            setters => setters
                .SetProperty(row => row.UpdatedAt, now)
                .SetProperty(row => row.Revision, row => row.Revision + 1),
            cancellationToken);
        var numbers = await changed.OrderBy(row => row.Number).Select(row => new { row.Id, row.Number, row.Title }).ToListAsync(cancellationToken);
        return [.. numbers.Select(row => (row.Id, row.Number, row.Title.Value))];
    }

    public void Add(TaskItem task) => db.Tasks.Add(task);

    public void Remove(TaskItem task) => db.Tasks.Remove(task);

    private static TaskColumn ColumnOf(Guid id, bool isDone, ColumnName name) => new(id, isDone, name.Value);

    /// <summary>A task of the project only, by ID or by the number of its task key (architecture: Authorization).</summary>
    private IQueryable<TaskItem> Find(Guid projectId, TaskLocator task)
    {
        var tasks = db.Tasks.Where(row => row.ProjectId == projectId);
        return task.Id is { } id ? tasks.Where(row => row.Id == id)
            : task.Key is { } key ? tasks.Where(row => row.Number == key.Number)
            : tasks.Where(_ => false);
    }
}
