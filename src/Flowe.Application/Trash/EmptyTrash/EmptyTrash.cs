// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Trash.EmptyTrash;

/// <summary>
/// "Empty trash": deletes everything in the project's trash that the user can see there
/// permanently (requirements §8.8). Available in the browser only (requirements §6.10).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record EmptyTrash(string ProjectKeyOrId) : ICommand<TrashPurge>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
