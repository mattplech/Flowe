// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// A project key in use or retired. Keys are never reused, so the row stays when its project is
/// deleted, with the project emptied and the retirement time set (requirements §7.1, architecture:
/// Task numbers and project keys). Its primary key makes every key unique, even when two projects
/// are created at the same moment.
/// </summary>
internal sealed class ProjectKeyClaim
{
    public required string Key { get; init; }

    public Guid? ProjectId { get; init; }

    public DateTimeOffset? RetiredAt { get; init; }
}

/// <summary>
/// The last task number given out in a project. Creating a task increments it with
/// <c>UPDATE … RETURNING</c>, so task creation is serialized without locking the project row
/// (architecture: Task numbers and project keys).
/// </summary>
internal sealed class ProjectTaskCounter
{
    public required Guid ProjectId { get; init; }

    public long LastNumber { get; init; }
}

/// <summary>
/// When anything in a project last changed, moved by the activity log writer just before each
/// commit and never backwards (ADR 0042).
/// </summary>
internal sealed class ProjectLastChange
{
    public required Guid ProjectId { get; init; }

    public required DateTimeOffset ChangedAt { get; init; }
}
