// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Tags.DeleteTag;

/// <summary>
/// Moves a tag to the project's trash, which hides it from every task until it is restored
/// (requirements §8.6, §8.8).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="TagId">The tag to delete.</param>
public sealed record DeleteTag(string ProjectKeyOrId, Guid TagId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
