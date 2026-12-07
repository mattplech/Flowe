// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Tasks.MoveTask;

/// <summary>
/// Moves a task within its column or to another (requirements §8.4): right after
/// <see cref="TaskMoveTarget.After"/> if that task is in the target column, otherwise right before
/// <see cref="TaskMoveTarget.Before"/> if it is, otherwise to the bottom. Moves never conflict with
/// edits (requirements §9.1).
/// </summary>
/// <param name="TaskKeyOrId">The task, by task key or internal ID.</param>
/// <param name="Target">Where it goes.</param>
public sealed record MoveTask(string TaskKeyOrId, TaskMoveTarget Target) : ICommand<TaskSummary>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}

/// <summary>Where a task goes: a column, and the tasks it goes between (architecture: Ordering algorithm).</summary>
/// <param name="ColumnId">The column it goes to, which may be the one it is in.</param>
/// <param name="After">The task it goes right after, by ID.</param>
/// <param name="Before">The task it goes right before, by ID, used when <paramref name="After"/> isn't in the column.</param>
public sealed record TaskMoveTarget(Guid ColumnId, Guid? After, Guid? Before);
