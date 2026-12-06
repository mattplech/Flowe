// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Columns.CreateColumn;

/// <summary>
/// "Add column": adds a slate column named "Column N", with the smallest unused N, last before the
/// done column (requirements §8.2). It is renamed and recolored afterwards.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record CreateColumn(string ProjectKeyOrId) : ICommand<BoardColumn>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
