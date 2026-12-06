// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;

namespace Flowe.Application.Columns;

/// <summary>Columns for commands. Every lookup stays within the authorized project (architecture: Authorization).</summary>
public interface IColumnRepository
{
    /// <summary>
    /// Locks the project's row, then the column's row if one is given, and loads all of the
    /// project's columns. Column names, placement and the column limit concern the whole project,
    /// and the column's lock keeps it from being deleted meanwhile (architecture: Concurrency).
    /// </summary>
    /// <returns>The columns, or none when the given column isn't one of the project's.</returns>
    Task<ProjectColumns?> LoadForChangeAsync(Guid projectId, Guid? lockedColumnId, CancellationToken cancellationToken);

    /// <summary>Locks and loads one column of the project, for deleting it.</summary>
    Task<Column?> GetForDeleteAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken);

    void Add(Column column);

    void Remove(Column column);
}
