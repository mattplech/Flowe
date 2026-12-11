// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Projects.CreateProjectTag;

/// <summary>
/// Adds a project tag in the project settings (requirements §7.1). Names are unique among the
/// project's tags regardless of letter case.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="Tag">The new project tag.</param>
public sealed record CreateProjectTag(string ProjectKeyOrId, NewProjectTagInput Tag) : ICommand<ProjectTagSummary>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
