// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Projects;

/// <summary>
/// A member's own state of a project: whether they starred it, and when they last opened it
/// (requirements §13.8). It exists only for members and goes with the membership, and it is kept
/// apart from the project, so starring or opening a project never locks the project's row
/// (architecture: Domain model).
/// </summary>
public interface IProjectUserStates
{
    /// <summary>Marks or unmarks the project as one of the user's favorites; false when the user isn't a member.</summary>
    Task<bool> SetFavoriteAsync(Guid projectId, Guid userId, bool favorite, CancellationToken cancellationToken);

    /// <summary>
    /// Records that the user opened the project's board at <paramref name="openedAt"/>; the time
    /// only moves forwards. False when the user isn't a member.
    /// </summary>
    Task<bool> RecordOpenedAsync(Guid projectId, Guid userId, DateTimeOffset openedAt, CancellationToken cancellationToken);
}
