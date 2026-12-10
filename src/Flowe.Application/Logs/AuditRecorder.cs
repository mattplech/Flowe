// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Common.Actors;
using Flowe.Application.Users;

namespace Flowe.Application.Logs;

/// <summary>
/// The one writer of audit entries, used by the event handlers that audit something. It is the
/// only code that fills the ranks, from the users as they are in the same transaction (ADR 0027).
/// </summary>
public sealed class AuditRecorder(
    IActorContext actorContext,
    IRequestContext requestContext,
    IUserRepository users,
    IAuditLog auditLog,
    TimeProvider timeProvider)
{
    private static readonly JsonSerializerOptions ChangeFormat = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// Records an action about a target user, or, with <paramref name="enteredUsername"/>, about a
    /// name that matches no account, such as a failed sign-in. <c>changes</c> are the values the
    /// action recorded, such as the invite link a registration used. With <paramref name="targetProject"/>,
    /// the entry is about a project, and its target rank is the rank of the project's Owner at that
    /// moment, unless a target user gives one (ADR 0027).
    /// </summary>
    public async Task RecordAsync(
        string action,
        Guid? targetUserId,
        CancellationToken cancellationToken,
        string? enteredUsername = null,
        IReadOnlyList<FieldChange>? changes = null,
        AuditedProject? targetProject = null)
    {
        var actor = actorContext.Actor;
        var actorUser = actor?.UserId is { } actorId ? await users.FindAsync(actorId, cancellationToken) : null;
        var target = targetUserId is { } targetId ? await users.FindAsync(targetId, cancellationToken) : null;
        var projectOwner = targetProject is not null && target is null
            ? await users.FindAsync(targetProject.OwnerId, cancellationToken)
            : null;
        var now = timeProvider.GetUtcNow();

        auditLog.Add(new AuditLogEntry
        {
            Id = Guid.CreateVersion7(now),
            OccurredAt = now,
            ActorUserId = actor?.UserId,

            // A request without an actor came without a credential, which only the web app sends.
            ActorChannel = actor?.Channel ?? AccessChannel.Browser,
            ActorClientName = actor?.ClientName,
            ActorRank = actorUser?.Rank,
            IpAddress = requestContext.IpAddress,
            UserAgent = Truncate(requestContext.UserAgent, AuditLogEntry.UserAgentMaxLength),
            Action = action,
            TargetUserId = targetUserId,
            TargetUsername = target?.Username.Value ?? enteredUsername,
            TargetRank = target?.Rank ?? projectOwner?.Rank,
            TargetProjectId = targetProject?.Id,
            TargetProjectKey = targetProject?.Key,
            TargetProjectName = targetProject?.Name,
            Changes = changes is { Count: > 0 } ? JsonSerializer.Serialize(changes, ChangeFormat) : null,
        });
    }

    private static string? Truncate(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength ? value[..maxLength] : value;
}

/// <summary>The project an audit entry is about: its identity and metadata, never its content (requirements §10.2).</summary>
/// <param name="Id">The project's ID.</param>
/// <param name="Key">The project's key.</param>
/// <param name="Name">The project's name.</param>
/// <param name="OwnerId">The project's Owner, whose rank decides who may read the entry.</param>
public sealed record AuditedProject(Guid Id, string Key, string Name, Guid OwnerId);
