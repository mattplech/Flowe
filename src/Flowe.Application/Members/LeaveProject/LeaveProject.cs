// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Members.LeaveProject;

/// <summary>
/// The signed-in member leaves the project, and is unassigned from its tasks (requirements §7.4).
/// The Owner can't leave before transferring the ownership. The web app asks for confirmation first.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record LeaveProject(string ProjectKeyOrId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
