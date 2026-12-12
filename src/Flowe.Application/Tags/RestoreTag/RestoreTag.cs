// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Tags.RestoreTag;

/// <summary>
/// Takes a tag out of the trash, with its places on tasks, also as the "Undo" of deleting it
/// (requirements §8.6, §8.8). Restoring a tag that isn't in the trash changes nothing.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="TagId">The tag in the trash.</param>
public sealed record RestoreTag(string ProjectKeyOrId, Guid TagId) : ICommand<TagSummary>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
