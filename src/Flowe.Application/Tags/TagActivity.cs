// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Domain.Tags;

namespace Flowe.Application.Tags;

/// <summary>Records the changes of tags in their project's activity log (requirements §10.1), labelled with the tag's name.</summary>
internal sealed class TagActivity(ActivityRecorder recorder)
    : IInTransactionEventHandler<TagCreated>,
        IInTransactionEventHandler<TagRenamed>,
        IInTransactionEventHandler<TagRecolored>,
        IInTransactionEventHandler<TagDeleted>,
        IInTransactionEventHandler<TagRestored>,
        IInTransactionEventHandler<TagPurged>
{
    public Task HandleAsync(TagCreated domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.TagCreated, domainEvent.TagId, domainEvent.Name);

    public Task HandleAsync(TagRenamed domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TagRenamed,
            domainEvent.TagId,
            domainEvent.NewName,
            new FieldChange("name", domainEvent.OldName, domainEvent.NewName));

    public Task HandleAsync(TagRecolored domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TagRecolored,
            domainEvent.TagId,
            domainEvent.Name,
            new FieldChange("color", ActivityColors.NameOf(domainEvent.OldColor), ActivityColors.NameOf(domainEvent.NewColor)));

    public Task HandleAsync(TagDeleted domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.TagDeleted, domainEvent.TagId, domainEvent.Name);

    public Task HandleAsync(TagRestored domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.TagRestored, domainEvent.TagId, domainEvent.Name);

    public Task HandleAsync(TagPurged domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.TagPurged, domainEvent.TagId, domainEvent.Name);

    private Task Record(Guid projectId, string action, Guid tagId, string label, FieldChange? change = null)
    {
        recorder.Record(
            projectId,
            action,
            new ActivityTarget(ActivityTargetTypes.Tag, tagId, label),
            changes: change is null ? null : [change]);
        return Task.CompletedTask;
    }
}
