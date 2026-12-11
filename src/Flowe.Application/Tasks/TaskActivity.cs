// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Application.Logs;
using Flowe.Application.Users;
using Flowe.Domain.Tasks;

namespace Flowe.Application.Tasks;

/// <summary>Records the changes of tasks in their project's activity log (requirements §10.1), labelled with the task key.</summary>
internal sealed class TaskActivity(ActivityRecorder recorder, IUserRepository users)
    : IInTransactionEventHandler<TaskCreated>,
        IInTransactionEventHandler<TaskUpdated>,
        IInTransactionEventHandler<TaskMoved>,
        IInTransactionEventHandler<TaskDeleted>,
        IInTransactionEventHandler<TaskAssigneeAdded>,
        IInTransactionEventHandler<TaskAssigneeRemoved>,
        IInTransactionEventHandler<MemberUnassigned>,
        IInTransactionEventHandler<TaskTagAdded>,
        IInTransactionEventHandler<TaskTagRemoved>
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

    public async Task HandleAsync(TaskAssigneeAdded domainEvent, CancellationToken cancellationToken) =>
        await Record(
            domainEvent.ProjectId,
            ActivityActions.TaskAssigneeAdded,
            domainEvent.TaskId,
            domainEvent.Key,
            [new FieldChange("assignees", null, await UsernameAsync(domainEvent.UserId, cancellationToken))]);

    public async Task HandleAsync(TaskAssigneeRemoved domainEvent, CancellationToken cancellationToken) =>
        await Record(
            domainEvent.ProjectId,
            ActivityActions.TaskAssigneeRemoved,
            domainEvent.TaskId,
            domainEvent.Key,
            [new FieldChange("assignees", await UsernameAsync(domainEvent.UserId, cancellationToken), null)]);

    /// <summary>One entry per task, as if the member had been unassigned from each (architecture: Hot paths and bulk changes).</summary>
    public async Task HandleAsync(MemberUnassigned domainEvent, CancellationToken cancellationToken)
    {
        FieldChange[] changes = [new("assignees", await UsernameAsync(domainEvent.UserId, cancellationToken), null)];
        foreach (var task in domainEvent.Tasks)
        {
            await Record(domainEvent.ProjectId, ActivityActions.TaskAssigneeRemoved, task.TaskId, task.Key, changes);
        }
    }

    public Task HandleAsync(TaskTagAdded domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskTagAdded,
            domainEvent.TaskId,
            domainEvent.Key,
            [new FieldChange("tags", null, domainEvent.TagName)]);

    public Task HandleAsync(TaskTagRemoved domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskTagRemoved,
            domainEvent.TaskId,
            domainEvent.Key,
            [new FieldChange("tags", domainEvent.TagName, null)]);

    private async Task<string> UsernameAsync(Guid userId, CancellationToken cancellationToken) =>
        (await users.FindAsync(userId, cancellationToken))?.Username.Value
            ?? throw new InvalidOperationException("Assigned users exist.");

    private Task Record(Guid projectId, string action, Guid taskId, string key, IReadOnlyList<FieldChange>? changes = null)
    {
        recorder.Record(projectId, action, new ActivityTarget(ActivityTargetTypes.Task, taskId, key), taskId, changes);
        return Task.CompletedTask;
    }
}
