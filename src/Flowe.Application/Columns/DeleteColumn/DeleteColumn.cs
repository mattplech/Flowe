// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Columns.DeleteColumn;

/// <summary>
/// Deletes a column with its tasks. Until the trash exists, deleting is permanent and available
/// in the browser only (requirements §8.11). The done column can't be deleted (requirements §8.2).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="ColumnId">The column to delete.</param>
public sealed record DeleteColumn(string ProjectKeyOrId, Guid ColumnId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
