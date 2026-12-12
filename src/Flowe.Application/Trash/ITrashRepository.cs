// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;
using Flowe.Domain.Tags;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Trash;

/// <summary>Deletes items from the trash permanently, many at a time (architecture: Hot paths and bulk changes).</summary>
public interface ITrashRepository
{
    /// <summary>
    /// Deletes the selected items permanently, in set-based statements: the columns first locked,
    /// then the tags, then the tasks, those in the deleted columns included, and finally the columns
    /// themselves (architecture: Concurrency).
    /// </summary>
    /// <returns>What was deleted, as events for the activity log; tasks deleted only because their column was aren't listed.</returns>
    Task<PurgedTrash> PurgeAsync(TrashSelection selection, CancellationToken cancellationToken);
}

/// <summary>Which items in the trash a permanent deletion takes.</summary>
/// <param name="ProjectId">One project's trash, or none for every project's.</param>
/// <param name="DeletedBefore">Only items deleted before this time, or none for every item.</param>
/// <param name="Tasks">Tasks in the trash on their own, whose column is on the board.</param>
/// <param name="TasksInDeletedColumns">Also tasks in the trash on their own whose column is in the trash but isn't selected.</param>
/// <param name="Columns">Columns in the trash, with every task in them.</param>
/// <param name="Tags">Tags in the trash, with their places on tasks.</param>
public sealed record TrashSelection(
    Guid? ProjectId,
    DateTimeOffset? DeletedBefore,
    bool Tasks,
    bool TasksInDeletedColumns,
    bool Columns,
    bool Tags);

/// <summary>The items a permanent deletion removed, as the events their activity entries are written from.</summary>
public sealed record PurgedTrash(IReadOnlyList<ColumnPurged> Columns, IReadOnlyList<TaskPurged> Tasks, IReadOnlyList<TagPurged> Tags);
