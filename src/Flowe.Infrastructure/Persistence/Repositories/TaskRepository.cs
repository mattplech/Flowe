// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Tasks;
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
            .Select(column => new { column.Id, column.IsDone })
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
        return new ColumnForNewTask(new TaskColumn(columns[0].Id, columns[0].IsDone), first);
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

    public void Add(TaskItem task) => db.Tasks.Add(task);

    public void Remove(TaskItem task) => db.Tasks.Remove(task);

    /// <summary>A task of the project only, by ID or by the number of its task key (architecture: Authorization).</summary>
    private IQueryable<TaskItem> Find(Guid projectId, TaskLocator task)
    {
        var tasks = db.Tasks.Where(row => row.ProjectId == projectId);
        return task.Id is { } id ? tasks.Where(row => row.Id == id)
            : task.Key is { } key ? tasks.Where(row => row.Number == key.Number)
            : tasks.Where(_ => false);
    }
}
