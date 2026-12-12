// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;

namespace Flowe.Application.Columns;

/// <summary>
/// The users' sort modes of columns (requirements §8.4), stored on the server so they follow each
/// user across devices. Only modes other than the manual order are stored.
/// </summary>
public interface IColumnSortModes
{
    /// <summary>
    /// Sets the user's sort mode of a column of the project; false when the project has no such
    /// column, as when it was deleted meanwhile.
    /// </summary>
    Task<bool> SetAsync(Guid projectId, Guid columnId, Guid userId, TaskSortMode mode, CancellationToken cancellationToken);
}
