// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Trash.PurgeColumn;

/// <summary>
/// Deletes a column in the trash permanently, with every task in it, those deleted on their own
/// included (requirements §8.8). Available in the browser only (requirements §6.10).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="ColumnId">The column in the trash.</param>
public sealed record PurgeColumn(string ProjectKeyOrId, Guid ColumnId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
