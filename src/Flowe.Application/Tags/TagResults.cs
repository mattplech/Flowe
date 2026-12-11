// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Tags;

internal static class TagResults
{
    /// <summary>A tag as the board shows it, read after the change, inside the same request.</summary>
    public static async Task<TagSummary> ReadAsync(ITagReader tags, Guid projectId, Guid tagId, CancellationToken cancellationToken) =>
        await tags.FindAsync(projectId, tagId, cancellationToken)
            ?? throw new InvalidOperationException("A tag that was just changed can be read.");
}
