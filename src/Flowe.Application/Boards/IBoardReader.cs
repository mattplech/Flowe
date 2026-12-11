// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Boards;

/// <summary>The read side of boards: projections straight into DTOs, without change tracking (architecture: Persistence).</summary>
public interface IBoardReader
{
    /// <summary>
    /// The project's board as the user sees it, with their favorite and sort modes, but without
    /// their permissions, which the caller adds.
    /// </summary>
    Task<Board> GetAsync(Guid projectId, Guid userId, CancellationToken cancellationToken);

    /// <summary>One column of the project, or none when the project has no such column.</summary>
    Task<BoardColumn?> FindColumnAsync(Guid projectId, Guid columnId, CancellationToken cancellationToken);
}
