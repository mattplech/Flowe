// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Boards;

namespace Flowe.Application.Columns;

internal static class ColumnResults
{
    /// <summary>A column as the board shows it, read after the change, inside the same request.</summary>
    public static async Task<BoardColumn> ReadAsync(IBoardReader boards, Guid projectId, Guid columnId, CancellationToken cancellationToken) =>
        await boards.FindColumnAsync(projectId, columnId, cancellationToken)
            ?? throw new InvalidOperationException("A column that was just changed can be read.");
}
