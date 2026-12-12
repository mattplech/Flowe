// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Columns.SetSortMode;

/// <summary>
/// Sets how the signed-in user sees a column's tasks (requirements §8.4). The sort mode is personal
/// and changes nothing for other members; the board always returns tasks in manual order, and the
/// client sorts them.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="ColumnId">The column, which must belong to the project.</param>
/// <param name="Mode">The sort mode from now on.</param>
public sealed record SetSortMode(string ProjectKeyOrId, Guid ColumnId, SortMode Mode) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
