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

    /// <summary>
    /// Locks a task's column, then the task, and loads it, for moving it to the trash (architecture:
    /// Concurrency). Only a task on the board is found.
    /// </summary>
    Task<TaskItem?> GetForDeleteAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the task's own column and the column it is restored to, if another one is given, in ID
    /// order, then the task, and loads it, whether it is in the trash or not (architecture:
    /// Concurrency). The task's own column is found in the trash too; the target only on the board.
    /// </summary>
    /// <returns>The task and its columns, or none when the project has no such task.</returns>
    Task<TaskForRestore?> GetForRestoreAsync(Guid projectId, TaskLocator task, Guid? targetColumnId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks a task's column, then the task, and loads it, for deleting it permanently from the
    /// trash: in the trash on its own, or in a column in the trash.
    /// </summary>
    /// <returns>The task and whether its column is in the trash, or none when the project has no such task in the trash.</returns>
    Task<(TaskItem Task, bool ColumnInTrash)?> GetForPurgeAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken);

    /// <summary>
    /// Locks the task's column and the target column, in ID order, then the task, and loads it with
    /// the places of every task in the target column (architecture: Concurrency).
    /// </summary>
    /// <returns>The task and its columns, or none when the project has no such task.</returns>
    Task<TaskForMove?> GetForMoveAsync(Guid projectId, TaskLocator task, Guid targetColumnId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks and loads every task of a column, those in the trash and the archive included, in ID
    /// order, to rebalance their keys. The column is already locked, so no task enters or leaves it meanwhile.
    /// </summary>
    Task<IReadOnlyList<TaskItem>> GetColumnForRebalanceAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken);

    /// <summary>Locks and loads a task of the project with its assignees, for changing them.</summary>
    Task<TaskItem?> GetWithAssigneesAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken);

    /// <summary>Locks and loads a task of the project with its tags, those in the trash included, for changing them.</summary>
    Task<TaskItem?> GetWithTagsAsync(Guid projectId, TaskLocator task, CancellationToken cancellationToken);

    /// <summary>
    /// Removes every assignment of the user in the project in one statement, and marks the tasks
    /// changed (architecture: Hot paths and bulk changes). The project's row is locked already.
    /// </summary>
    /// <returns>The tasks the user was unassigned from, with their numbers and titles.</returns>
    Task<IReadOnlyList<(Guid TaskId, long Number, string Title)>> UnassignEverywhereAsync(
        Guid projectId,
        Guid userId,
        DateTimeOffset now,
        CancellationToken cancellationToken);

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

/// <summary>A task about to come back from the trash, with its own column and the one it may go to instead.</summary>
/// <param name="Task">The task, locked.</param>
/// <param name="Own">The column the task belongs to.</param>
/// <param name="OwnInTrash">Whether that column is in the trash.</param>
/// <param name="Target">The other column asked for, on the board; none when none was asked for, or the project has no such column on its board.</param>
/// <param name="TargetLastOrderKey">
/// The highest ordering key in <paramref name="Target"/>, those of tasks in the trash and the archive
/// included, after which a task restored there goes (architecture: Ordering algorithm); none when it has no tasks.
/// </param>
public sealed record TaskForRestore(TaskItem Task, TaskColumn Own, bool OwnInTrash, TaskColumn? Target, OrderKey? TargetLastOrderKey);

/// <summary>A task about to move, with the columns it moves between.</summary>
/// <param name="Task">The task, locked.</param>
/// <param name="Source">The column it is in.</param>
/// <param name="Target">The column it moves to; none when the project has no such column.</param>
/// <param name="TargetTasks">
/// Every task of the target column, those in the trash and the archive included, in manual order;
/// it includes the moved task when it stays in its column.
/// </param>
public sealed record TaskForMove(TaskItem Task, TaskColumn Source, TaskColumn? Target, IReadOnlyList<PlacedTask> TargetTasks);
