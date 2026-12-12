// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Tasks.RestoreTask;

/// <summary>
/// Takes a task out of the trash (requirements §8.8), also as the "Undo" of deleting it: back to
/// its own column at its own place, or to the bottom of another column on the board. A task whose
/// own column is in the trash too goes to another column, or waits until the column is restored:
/// without a column, it is refused with <c>task.column_in_trash</c>. Restoring a task that is on
/// the board changes nothing.
/// </summary>
/// <param name="TaskKeyOrId">The task, by task key or internal ID.</param>
/// <param name="Target">Where it goes; without it, or without a column in it, to its own column.</param>
public sealed record RestoreTask(string TaskKeyOrId, TaskRestoreTarget? Target) : ICommand<TaskSummary>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.ForTask(TaskKeyOrId);
}

/// <summary>Where a restored task goes.</summary>
/// <param name="ColumnId">A column on the board other than its own, whose bottom it goes to; none for its own column.</param>
public sealed record TaskRestoreTarget(Guid? ColumnId);
