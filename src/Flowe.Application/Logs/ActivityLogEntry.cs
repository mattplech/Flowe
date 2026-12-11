// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;

namespace Flowe.Application.Logs;

/// <summary>
/// One entry of a project's activity log (requirements §10.1), deleted together with its project.
/// </summary>
public sealed class ActivityLogEntry
{
    public const int ActionMaxLength = 64;
    public const int TargetTypeMaxLength = 32;
    public const int TargetLabelMaxLength = 200;

    public required Guid Id { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    /// <summary>The project the change was made in.</summary>
    public required Guid ProjectId { get; init; }

    public Guid? ActorUserId { get; init; }

    public required AccessChannel ActorChannel { get; init; }

    /// <summary>A snapshot of the token's or connection's name, shown as "John (via Claude)" (requirements §5.3).</summary>
    public string? ActorClientName { get; init; }

    /// <summary>What happened, such as <c>task.moved</c>.</summary>
    public required string Action { get; init; }

    /// <summary>The task whose history the entry belongs to, if any.</summary>
    public Guid? TaskId { get; init; }

    /// <summary>
    /// A snapshot of the task's title when it happened, so the entry still names the task after it
    /// is renamed or deleted. Entries written before titles were recorded have none.
    /// </summary>
    public string? TaskTitle { get; init; }

    public required string TargetType { get; init; }

    public required Guid TargetId { get; init; }

    /// <summary>A snapshot of the target's name when it happened, such as <c>WEB-42</c> or a column name.</summary>
    public required string TargetLabel { get; init; }

    /// <summary>The changed fields with their old and new values, as JSON.</summary>
    public string? Changes { get; init; }
}
