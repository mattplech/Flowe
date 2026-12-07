// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Boards.GetBoard;

/// <summary>Opens a project's board (requirements §8.1): the project, its columns and the user's permissions.</summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record GetBoard(string ProjectKeyOrId) : IQuery<Board>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
