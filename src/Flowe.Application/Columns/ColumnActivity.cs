// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Domain.Columns;

namespace Flowe.Application.Columns;

/// <summary>Records the changes of columns in their project's activity log (requirements §10.1).</summary>
internal sealed class ColumnActivity(ActivityRecorder recorder)
    : IInTransactionEventHandler<ColumnCreated>,
        IInTransactionEventHandler<ColumnRenamed>,
        IInTransactionEventHandler<ColumnRecolored>,
        IInTransactionEventHandler<ColumnMoved>,
        IInTransactionEventHandler<ColumnDeleted>,
        IInTransactionEventHandler<ColumnRestored>,
        IInTransactionEventHandler<ColumnPurged>
{
    public Task HandleAsync(ColumnCreated domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.ColumnCreated, domainEvent.ColumnId, domainEvent.Name);

    public Task HandleAsync(ColumnRenamed domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.ColumnRenamed,
            domainEvent.ColumnId,
            domainEvent.NewName,
            new FieldChange("name", domainEvent.OldName, domainEvent.NewName));

    public Task HandleAsync(ColumnRecolored domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.ColumnRecolored,
            domainEvent.ColumnId,
            domainEvent.Name,
            new FieldChange("color", ActivityColors.NameOf(domainEvent.OldColor), ActivityColors.NameOf(domainEvent.NewColor)));

    public Task HandleAsync(ColumnMoved domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.ColumnMoved, domainEvent.ColumnId, domainEvent.Name);

    public Task HandleAsync(ColumnDeleted domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.ColumnDeleted, domainEvent.ColumnId, domainEvent.Name);

    public Task HandleAsync(ColumnRestored domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.ColumnRestored, domainEvent.ColumnId, domainEvent.Name);

    public Task HandleAsync(ColumnPurged domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.ColumnPurged, domainEvent.ColumnId, domainEvent.Name);

    private Task Record(Guid projectId, string action, Guid columnId, string label, FieldChange? change = null)
    {
        recorder.Record(
            projectId,
            action,
            new ActivityTarget(ActivityTargetTypes.Column, columnId, label),
            changes: change is null ? null : [change]);
        return Task.CompletedTask;
    }
}
