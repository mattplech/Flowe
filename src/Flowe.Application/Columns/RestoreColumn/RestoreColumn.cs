// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Columns.RestoreColumn;

/// <summary>
/// Takes a column out of the trash at its own place, with the tasks deleted together with it, also
/// as the "Undo" of deleting it (requirements §8.8). Tasks deleted on their own before the column
/// stay in the trash. Restoring a column that is on the board changes nothing.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="ColumnId">The column in the trash.</param>
public sealed record RestoreColumn(string ProjectKeyOrId, Guid ColumnId) : ICommand<BoardColumn>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
