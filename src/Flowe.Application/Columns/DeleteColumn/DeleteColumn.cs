// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Columns.DeleteColumn;

/// <summary>
/// Moves a column with its tasks to the project's trash, from which it can be restored for 30 days
/// (requirements §8.2, §8.8). The done column can't be deleted.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="ColumnId">The column to delete.</param>
public sealed record DeleteColumn(string ProjectKeyOrId, Guid ColumnId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
