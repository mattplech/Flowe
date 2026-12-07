// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks;

/// <summary>Records the changes of tasks in their project's activity log (requirements §10.1), labelled with the task key.</summary>
internal sealed class TaskActivity(ActivityRecorder recorder)
    : IInTransactionEventHandler<TaskCreated>,
        IInTransactionEventHandler<TaskUpdated>,
        IInTransactionEventHandler<TaskMoved>,
        IInTransactionEventHandler<TaskDeleted>
{
    public Task HandleAsync(TaskCreated domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.TaskCreated, domainEvent.TaskId, domainEvent.Key);

    public Task HandleAsync(TaskUpdated domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskUpdated,
            domainEvent.TaskId,
            domainEvent.Key,
            [.. domainEvent.Changes.Select(change => new FieldChange(change.Field, change.OldValue, change.NewValue))]);

    /// <summary>A move to another column records the column's change; reordering within a column records only the move.</summary>
    public Task HandleAsync(TaskMoved domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskMoved,
            domainEvent.TaskId,
            domainEvent.Key,
            domainEvent.FromColumnId == domainEvent.ToColumnId
                ? null
                : [new FieldChange("column", domainEvent.FromColumnName, domainEvent.ToColumnName)]);

    /// <summary>The log has no link to tasks themselves, so the entries of a deleted task keep its ID.</summary>
    public Task HandleAsync(TaskDeleted domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.TaskDeleted, domainEvent.TaskId, domainEvent.Key);

    private Task Record(Guid projectId, string action, Guid taskId, string key, IReadOnlyList<FieldChange>? changes = null)
    {
        recorder.Record(projectId, action, new ActivityTarget(ActivityTargetTypes.Task, taskId, key), taskId, changes);
        return Task.CompletedTask;
    }
}
