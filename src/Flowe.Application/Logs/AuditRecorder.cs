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
    /// action recorded, such as the invite link a registration used.
    /// </summary>
    public async Task RecordAsync(
        string action,
        Guid? targetUserId,
        CancellationToken cancellationToken,
        string? enteredUsername = null,
        IReadOnlyList<FieldChange>? changes = null)
    {
        var actor = actorContext.Actor;
        var actorUser = actor?.UserId is { } actorId ? await users.FindAsync(actorId, cancellationToken) : null;
        var target = targetUserId is { } targetId ? await users.FindAsync(targetId, cancellationToken) : null;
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
            TargetRank = target?.Rank,
            Changes = changes is { Count: > 0 } ? JsonSerializer.Serialize(changes, ChangeFormat) : null,
        });
    }

    private static string? Truncate(string? value, int maxLength) =>
        value is { Length: var length } && length > maxLength ? value[..maxLength] : value;
}
