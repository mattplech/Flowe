// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Tags.DeleteTag;

/// <summary>
/// Deletes a tag, which removes it from every task. Until the trash exists, deleting is permanent
/// and available in the browser only (requirements §8.11).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="TagId">The tag to delete.</param>
public sealed record DeleteTag(string ProjectKeyOrId, Guid TagId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
