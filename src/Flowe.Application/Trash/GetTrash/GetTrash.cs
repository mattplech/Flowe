// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Trash.GetTrash;

/// <summary>
/// A project's trash, as the trash view shows it (requirements §8.8): only what the user's
/// permissions let them see there, which may be nothing.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record GetTrash(string ProjectKeyOrId) : IQuery<TrashContents>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
