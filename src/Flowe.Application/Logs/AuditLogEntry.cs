// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Application.Common.Actors;

namespace Flowe.Application.Logs;

/// <summary>
/// One entry of the system audit log (requirements §10.2): append-only, without foreign keys, so it
/// survives account anonymization unchanged, and never with project content. The ranks are the
/// system ranks at the moment of the event, which decide who may read the entry (ADR 0027).
/// </summary>
public sealed class AuditLogEntry
{
    public const int ActionMaxLength = 64;
    public const int UserAgentMaxLength = 512;

    public required Guid Id { get; init; }

    public required DateTimeOffset OccurredAt { get; init; }

    public Guid? ActorUserId { get; init; }

    public required AccessChannel ActorChannel { get; init; }

    public string? ActorClientName { get; init; }

    public int? ActorRank { get; init; }

    public IPAddress? IpAddress { get; init; }

    public string? UserAgent { get; init; }

    /// <summary>What happened, as a stable code from <see cref="AuditActions"/>.</summary>
    public required string Action { get; init; }

    public Guid? TargetUserId { get; init; }

    /// <summary>The target's username when the event happened, or the name entered for an unknown account.</summary>
    public string? TargetUsername { get; init; }

    public int? TargetRank { get; init; }

    /// <summary>The project the action was about, if any. No foreign key: the entry outlives the project.</summary>
    public Guid? TargetProjectId { get; init; }

    /// <summary>The project's key when the event happened.</summary>
    public string? TargetProjectKey { get; init; }

    /// <summary>The project's name when the event happened: metadata, never project content (requirements §10.2).</summary>
    public string? TargetProjectName { get; init; }

    /// <summary>Old and new values where the action has any, as JSON, like the activity log's changes.</summary>
    public string? Changes { get; init; }
}
