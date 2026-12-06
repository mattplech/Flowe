// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Ordering;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks;

/// <summary>Tasks for commands. Every lookup stays within the authorized project (architecture: Authorization).</summary>
public interface ITaskRepository
{
    /// <summary>
    /// Takes the project's next task number, locking its task counter until the transaction ends,
    /// so tasks of one project are created one after another (architecture: Task numbers and project keys).
    /// </summary>
    Task<long> TakeNextNumberAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>The project's tasks that count toward its task limit: those in the trash too, archived ones not (requirements §14.5).</summary>
    Task<int> CountTowardLimitAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks a column of the project for a new task, so it can't be deleted meanwhile and no other
    /// task takes the top place at the same time.
    /// </summary>
    /// <returns>The column, or none when the project has no such column.</returns>
    Task<ColumnForNewTask?> LockColumnAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken);

    /// <summary>Locks and loads a task of the project, for editing its fields.</summary>
    Task<TaskItem?> GetForEditAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken);

    /// <summary>Locks a task's column, then the task, and loads it, for deleting it (architecture: Concurrency).</summary>
    Task<TaskItem?> GetForDeleteAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken);

    void Add(TaskItem task);

    void Remove(TaskItem task);
}

/// <summary>A column about to receive a new task: whether it is the done column, and its first task's place.</summary>
/// <param name="Column">The column.</param>
/// <param name="FirstOrderKey">
/// The lowest ordering key of the column's tasks, those in the trash and the archive included,
/// whose places stay reserved (architecture: Ordering algorithm); none when the column has none.
/// </param>
public sealed record ColumnForNewTask(TaskColumn Column, OrderKey? FirstOrderKey);
