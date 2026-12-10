// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Projects.GetProject;

/// <summary>
/// A project as Project details shows it, with the user's permissions in it (requirements §7.1).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record GetProject(string ProjectKeyOrId) : IQuery<ProjectDetails>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
