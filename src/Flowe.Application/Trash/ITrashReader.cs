// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Trash;

/// <summary>Reads a project's trash. Its queries switch the soft-delete filter off and apply the visibility rules themselves.</summary>
public interface ITrashReader
{
    /// <summary>The project's trash, holding only what <paramref name="visibility"/> lets the user see (requirements §8.8).</summary>
    Task<TrashContents> GetAsync(Guid projectId, TrashVisibility visibility, CancellationToken cancellationToken);
}

/// <summary>
/// What a user may see in the trash, from their permissions (requirements §8.8).
/// </summary>
/// <param name="Tasks">Tasks in the trash whose column is on the board: DeleteTask.</param>
/// <param name="Columns">Columns in the trash with every task in them: ManageColumns.</param>
/// <param name="Tags">Tags in the trash: ManageTags.</param>
public sealed record TrashVisibility(bool Tasks, bool Columns, bool Tags)
{
    public bool Any => Tasks || Columns || Tags;
}
