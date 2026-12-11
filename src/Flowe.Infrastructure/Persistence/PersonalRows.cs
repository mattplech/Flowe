// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// A member's own state of a project: the favorite star and when they last opened its board
/// (requirements §13.8). A foreign key to the membership, which cascades, makes it exist only for
/// members and go with the membership, so leaving a project removes it from the favorites. It is
/// kept apart from the project, so starring or opening one never locks the project's row
/// (architecture: Domain model). Personal settings aren't changes in the project, so they don't
/// move its last change time (ADR 0042).
/// </summary>
internal sealed class ProjectUserState
{
    public required Guid ProjectId { get; init; }

    public required Guid UserId { get; init; }

    public bool Favorite { get; init; }

    public DateTimeOffset? LastOpenedAt { get; init; }
}

/// <summary>
/// A user's sort mode of a column other than the manual order (requirements §8.4). The manual
/// order is the default, so choosing it removes the row.
/// </summary>
internal sealed class ColumnSortPreference
{
    public required Guid ColumnId { get; init; }

    public required Guid UserId { get; init; }

    public required TaskSortMode Mode { get; init; }
}
