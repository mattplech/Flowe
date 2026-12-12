// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Projects.DeleteProjectTag;

/// <summary>
/// Deletes a project tag for good, without trash (requirements §7.1). One that is already gone
/// changes nothing. The web app sends it only when the Undo popup has run out.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="TagId">The project tag to delete.</param>
public sealed record DeleteProjectTag(string ProjectKeyOrId, Guid TagId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
