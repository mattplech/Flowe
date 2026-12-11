// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Projects.SetFavorite;

/// <summary>
/// Marks a project as one of the signed-in member's favorites, or unmarks it (requirements §13.8).
/// Favorites are personal: they make up the home page's Favorites tab and come first in the
/// navigation menu. Leaving the project removes it from the favorites.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="Favorite">Whether the project is a favorite from now on.</param>
public sealed record SetFavorite(string ProjectKeyOrId, bool Favorite) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
