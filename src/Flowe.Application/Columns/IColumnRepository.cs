// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;

namespace Flowe.Application.Columns;

/// <summary>Columns for commands. Every lookup stays within the authorized project (architecture: Authorization).</summary>
public interface IColumnRepository
{
    /// <summary>
    /// Locks the project's row, then the column's row if one is given, and loads all of the
    /// project's columns, those in the trash included. Column names, placement and the column limit
    /// concern the whole project, and the column's lock keeps it from being deleted or restored
    /// meanwhile (architecture: Concurrency).
    /// </summary>
    /// <returns>The columns, or none when the given column isn't one of the project's, on the board or in the trash.</returns>
    Task<ProjectColumns?> LoadForChangeAsync(Guid projectId, Guid? lockedColumnId, CancellationToken cancellationToken);

    /// <summary>Locks and loads one column of the project on the board, for moving it to the trash.</summary>
    Task<Column?> GetForDeleteAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken);

    /// <summary>
    /// Locks and loads one column of the project in the trash, for deleting it permanently with
    /// every task in it, which the database removes with it.
    /// </summary>
    Task<Column?> GetForPurgeAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken);

    void Add(Column column);

    void Remove(Column column);
}
