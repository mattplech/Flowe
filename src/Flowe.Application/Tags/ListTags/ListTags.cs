// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Tags.ListTags;

/// <summary>The tags of a project's tasks, in the order they were created (requirements §8.6).</summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record ListTags(string ProjectKeyOrId) : IQuery<IReadOnlyList<TagSummary>>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
