// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Trash.PurgeTag;

/// <summary>
/// Deletes a tag in the trash permanently, which removes it from every task (requirements §8.8).
/// Available in the browser only (requirements §6.10).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="TagId">The tag in the trash.</param>
public sealed record PurgeTag(string ProjectKeyOrId, Guid TagId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
