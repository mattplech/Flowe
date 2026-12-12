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
        IInTransactionEventHandler<TaskRestored>,
        IInTransactionEventHandler<TaskPurged>,
        IInTransactionEventHandler<TaskAssigneeAdded>,
        IInTransactionEventHandler<TaskAssigneeRemoved>,
        IInTransactionEventHandler<MemberUnassigned>,
        IInTransactionEventHandler<TaskTagAdded>,
        IInTransactionEventHandler<TaskTagRemoved>
{
    private const string DescriptionField = "description";

    /// <summary>The column the task was created in is recorded as its first column.</summary>
    public Task HandleAsync(TaskCreated domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskCreated,
            TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title),
            [new FieldChange("column", null, domainEvent.ColumnName)]);

    /// <summary>The description is recorded as changed, without its text (requirements §10.1).</summary>
    public Task HandleAsync(TaskUpdated domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskUpdated,
            TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title),
            [
                .. domainEvent.Changes.Select(change => change.Field == DescriptionField
                    ? FieldChange.WithoutValues(change.Field)
                    : new FieldChange(change.Field, change.OldValue, change.NewValue)),
            ]);

    /// <summary>A move to another column records the column's change; reordering within a column records only the move.</summary>
    public Task HandleAsync(TaskMoved domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskMoved,
            TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title),
            domainEvent.FromColumnId == domainEvent.ToColumnId
                ? null
                : [new FieldChange("column", domainEvent.FromColumnName, domainEvent.ToColumnName)]);

    public Task HandleAsync(TaskDeleted domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.TaskDeleted, TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title));

    /// <summary>A task restored to another column than its own records the column's change, like a move.</summary>
    public Task HandleAsync(TaskRestored domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskRestored,
            TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title),
            domainEvent.FromColumnId == domainEvent.ToColumnId
                ? null
                : [new FieldChange("column", domainEvent.FromColumnName, domainEvent.ToColumnName)]);

    /// <summary>The log has no link to tasks themselves, so the entries of a task deleted permanently keep its ID.</summary>
    public Task HandleAsync(TaskPurged domainEvent, CancellationToken cancellationToken) =>
        Record(domainEvent.ProjectId, ActivityActions.TaskPurged, TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title));

    public async Task HandleAsync(TaskAssigneeAdded domainEvent, CancellationToken cancellationToken) =>
        await Record(
            domainEvent.ProjectId,
            ActivityActions.TaskAssigneeAdded,
            TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title),
            [new FieldChange("assignees", null, await UsernameAsync(domainEvent.UserId, cancellationToken)) { NewUserId = domainEvent.UserId }]);

    public async Task HandleAsync(TaskAssigneeRemoved domainEvent, CancellationToken cancellationToken) =>
        await Record(
            domainEvent.ProjectId,
            ActivityActions.TaskAssigneeRemoved,
            TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title),
            [new FieldChange("assignees", await UsernameAsync(domainEvent.UserId, cancellationToken), null) { OldUserId = domainEvent.UserId }]);

    /// <summary>One entry per task, as if the member had been unassigned from each (architecture: Hot paths and bulk changes).</summary>
    public async Task HandleAsync(MemberUnassigned domainEvent, CancellationToken cancellationToken)
    {
        FieldChange[] changes =
        [
            new("assignees", await UsernameAsync(domainEvent.UserId, cancellationToken), null) { OldUserId = domainEvent.UserId },
        ];
        foreach (var task in domainEvent.Tasks)
        {
            await Record(domainEvent.ProjectId, ActivityActions.TaskAssigneeRemoved, TaskOf(task.TaskId, task.Key, task.Title), changes);
        }
    }

    public Task HandleAsync(TaskTagAdded domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskTagAdded,
            TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title),
            [new FieldChange("tags", null, domainEvent.TagName)]);

    public Task HandleAsync(TaskTagRemoved domainEvent, CancellationToken cancellationToken) =>
        Record(
            domainEvent.ProjectId,
            ActivityActions.TaskTagRemoved,
            TaskOf(domainEvent.TaskId, domainEvent.Key, domainEvent.Title),
            [new FieldChange("tags", domainEvent.TagName, null)]);

    private static EntryTask TaskOf(Guid taskId, string key, string title) => new(taskId, key, title);

    private async Task<string> UsernameAsync(Guid userId, CancellationToken cancellationToken) =>
        (await users.FindAsync(userId, cancellationToken))?.Username.Value
            ?? throw new InvalidOperationException("Assigned users exist.");

    private Task Record(Guid projectId, string action, EntryTask task, IReadOnlyList<FieldChange>? changes = null)
    {
        recorder.Record(
            projectId,
            action,
            new ActivityTarget(ActivityTargetTypes.Task, task.Id, task.Key),
            new ActivityTask(task.Id, task.Title),
            changes);
        return Task.CompletedTask;
    }

    /// <summary>The task an entry is about: its key labels the entry, and its title is the snapshot beside it.</summary>
    private sealed record EntryTask(Guid Id, string Key, string Title);
}
