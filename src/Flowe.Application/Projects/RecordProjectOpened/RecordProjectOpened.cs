// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Projects.RecordProjectOpened;

/// <summary>
/// Records that the signed-in member opened the project's board, which fills the home page's
/// "Pick up where you left off" (requirements §13.8). The web app sends it each time it opens a
/// board. It is a command of its own, so loading a board stays a query.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record RecordProjectOpened(string ProjectKeyOrId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
