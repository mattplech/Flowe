// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Tags;

/// <summary>The read side of tags: projections straight into DTOs, without change tracking (architecture: Persistence).</summary>
public interface ITagReader
{
    /// <summary>The project's tags outside the trash, in the order they were created.</summary>
    Task<IReadOnlyList<TagSummary>> ListAsync(Guid projectId, CancellationToken cancellationToken);

    /// <summary>One tag of the project, or none when the project has no such tag outside the trash.</summary>
    Task<TagSummary?> FindAsync(Guid projectId, Guid tagId, CancellationToken cancellationToken);
}
