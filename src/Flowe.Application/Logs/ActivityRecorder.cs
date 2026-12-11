// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Application.Common.Actors;

namespace Flowe.Application.Logs;

/// <summary>
/// The one writer of activity entries, used by the event handlers of project changes. The actor
/// comes from the actor context, so every entry says who acted and through which channel. Writing
/// an entry also moves its project's last change time (ADR 0042).
/// </summary>
public sealed class ActivityRecorder(IActorContext actorContext, IActivityLog activityLog, TimeProvider timeProvider)
{
    private static readonly JsonSerializerOptions ChangeFormat = new(JsonSerializerDefaults.Web);

    public void Record(
        Guid projectId,
        string action,
        ActivityTarget target,
        ActivityTask? task = null,
        IReadOnlyList<FieldChange>? changes = null)
    {
        var actor = actorContext.Actor
            ?? throw new InvalidOperationException("Project changes are made by an actor; anonymous requests change no project.");
        var now = timeProvider.GetUtcNow();

        activityLog.Add(new ActivityLogEntry
        {
            Id = Guid.CreateVersion7(now),
            OccurredAt = now,
            ProjectId = projectId,
            ActorUserId = actor.UserId,
            ActorChannel = actor.Channel,
            ActorClientName = actor.ClientName,
            Action = action,
            TaskId = task?.Id,
            TaskTitle = task is null ? null : Truncate(task.Title, ActivityLogEntry.TargetLabelMaxLength),
            TargetType = target.Type,
            TargetId = target.Id,
            TargetLabel = Truncate(target.Label, ActivityLogEntry.TargetLabelMaxLength),
            Changes = changes is { Count: > 0 } ? JsonSerializer.Serialize(changes, ChangeFormat) : null,
        });
    }

    private static string Truncate(string value, int maxLength) => value.Length > maxLength ? value[..maxLength] : value;
}
