// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Ordering;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Domain.Tests.Tasks;

/// <summary>Requirements §8.2, §8.3 and §9.1: creating and editing tasks, "Completed at" and conflict detection.</summary>
public sealed class TaskItemTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly TaskKey Key = TaskKey.Of(ProjectKey.Create("WEB"), 42);
    private static readonly Guid DeleterId = Guid.NewGuid();

    [Fact]
    public void A_new_task_has_version_1_and_is_updated_when_created()
    {
        var task = NewTask(isDone: false);

        (task.Number, task.Version, task.Revision).ShouldBe((42L, 1, 1L));
        task.UpdatedAt.ShouldBe(TestData.Now);
        task.CompletedAt.ShouldBeNull();
        task.DeletedAt.ShouldBeNull();
        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskCreated(ProjectId, task.Id, "WEB-42", "Pricing page copy", task.ColumnId, "To Do"));
    }

    [Fact]
    public void A_task_created_in_the_done_column_is_completed_at_its_creation() =>
        NewTask(isDone: true).CompletedAt.ShouldBe(TestData.Now);

    [Fact]
    public void The_preview_follows_the_description()
    {
        var task = NewTask(isDone: false, description: "## Scope\n\n- **Table** of plans");
        task.DescriptionPreview.ShouldBe("Scope Table of plans");

        task.Update(Key, Edits(description: MarkdownText.Create("Just *this*", TaskItem.DescriptionMaxLength)), null, Later);

        task.DescriptionPreview.ShouldBe("Just this");
    }

    [Fact]
    public void An_edit_changes_the_fields_given_and_records_each_change()
    {
        var task = NewTask(isDone: false);
        task.PullEvents();
        var due = new DateTimeOffset(2026, 12, 24, 22, 59, 0, TimeSpan.Zero);

        task.Update(Key, Edits(title: TaskTitle.Create("Pricing copy"), priority: TaskPriority.High, dueAt: new DueDateEdit(due)), 1, Later)
            .IsSuccess.ShouldBeTrue();

        (task.Title.Value, task.Priority, task.DueAt).ShouldBe(("Pricing copy", TaskPriority.High, (DateTimeOffset?)due));
        (task.Version, task.Revision, task.UpdatedAt).ShouldBe((2, 2L, Later));
        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskUpdated(ProjectId, task.Id, "WEB-42", "Pricing copy",
        [
            new TaskFieldChange("title", "Pricing page copy", "Pricing copy"),
            new TaskFieldChange("priority", "normal", "high"),
            new TaskFieldChange("dueAt", null, "2026-12-24T22:59:00.0000000+00:00"),
        ]), new TaskUpdatedComparer());
    }

    [Fact]
    public void Clearing_the_due_date_is_an_edit_and_leaving_it_out_is_not()
    {
        var task = NewTask(isDone: false, dueAt: TestData.Now.AddDays(1));

        task.Update(Key, Edits(), null, Later);
        task.DueAt.ShouldNotBeNull();
        task.Update(Key, Edits(dueAt: new DueDateEdit(null)), null, Later);

        task.DueAt.ShouldBeNull();
        task.Version.ShouldBe(2);
    }

    [Fact]
    public void An_edit_that_changes_nothing_keeps_the_version_and_the_update_time()
    {
        var task = NewTask(isDone: false);
        task.PullEvents();

        task.Update(Key, Edits(title: TaskTitle.Create("Pricing page copy"), priority: TaskPriority.Normal), 1, Later).IsSuccess.ShouldBeTrue();

        (task.Version, task.UpdatedAt).ShouldBe((1, TestData.Now));
        task.PullEvents().ShouldBeEmpty();
    }

    [Fact]
    public void An_edit_made_on_an_older_version_is_a_conflict_and_changes_nothing()
    {
        var task = NewTask(isDone: false);
        task.Update(Key, Edits(title: TaskTitle.Create("First")), 1, Later);

        task.Update(Key, Edits(title: TaskTitle.Create("Second")), 1, Later).Error.ShouldBe(Versions.Conflict);

        (task.Title.Value, task.Version).ShouldBe(("First", 2));
    }

    [Fact]
    public void Without_a_version_the_last_edit_wins()
    {
        var task = NewTask(isDone: false);
        task.Update(Key, Edits(title: TaskTitle.Create("First")), null, Later);

        task.Update(Key, Edits(title: TaskTitle.Create("Second")), null, Later).IsSuccess.ShouldBeTrue();

        task.Title.Value.ShouldBe("Second");
    }

    [Fact]
    public void Deleting_moves_the_task_to_the_trash_in_its_column_and_place()
    {
        var task = NewTask(isDone: false);
        task.PullEvents();
        var (column, place) = (task.ColumnId, task.OrderKey);

        task.MoveToTrash(Key, DeleterId, Later);
        task.MoveToTrash(Key, Guid.NewGuid(), Later.AddHours(1));

        (task.IsInTrash, task.DeletedAt, task.DeletedBy).ShouldBe((true, (DateTimeOffset?)Later, (Guid?)DeleterId));
        (task.ColumnId, task.OrderKey, task.UpdatedAt, task.Revision).ShouldBe((column, place, TestData.Now, 2L));
        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskDeleted(ProjectId, task.Id, "WEB-42", "Pricing page copy"));
    }

    [Fact]
    public void Restoring_to_its_own_column_returns_the_task_to_its_place()
    {
        var task = NewTask(isDone: false);
        var column = new TaskColumn(task.ColumnId, false, "To Do");
        var place = task.OrderKey;
        task.MoveToTrash(Key, DeleterId, Later);
        task.PullEvents();

        task.Restore(Key, column, column, orderKey: null, Later.AddHours(1));

        (task.IsInTrash, task.DeletedBy, task.ColumnId, task.OrderKey, task.UpdatedAt).ShouldBe((false, (Guid?)null, column.Id, place, TestData.Now));
        task.Revision.ShouldBe(3L);
        task.PullEvents().ShouldHaveSingleItem()
            .ShouldBe(new TaskRestored(ProjectId, task.Id, "WEB-42", "Pricing page copy", column.Id, "To Do", column.Id, "To Do"));
    }

    [Fact]
    public void Restoring_to_another_column_counts_as_a_move_for_completed_at()
    {
        var task = NewTask(isDone: true);
        var done = new TaskColumn(task.ColumnId, true, "Done");
        var open = new TaskColumn(Guid.NewGuid(), false, "To Do");
        task.MoveToTrash(Key, DeleterId, Later);
        var key = OrderKey.Between(null, null);

        task.Restore(Key, done, open, key, Later.AddHours(1));

        (task.ColumnId, task.OrderKey, task.UpdatedAt, task.CompletedAt).ShouldBe((open.Id, key, Later.AddHours(1), (DateTimeOffset?)null));
        task.IsInTrash.ShouldBeFalse();
    }

    [Fact]
    public void A_task_deleted_with_its_column_is_restored_by_moving_it_to_another_column()
    {
        var task = NewTask(isDone: false);
        var deleted = new TaskColumn(task.ColumnId, false, "Review");
        var done = new TaskColumn(Guid.NewGuid(), true, "Done");
        task.PullEvents();

        task.Restore(Key, deleted, deleted, orderKey: null, Later);
        task.PullEvents().ShouldBeEmpty();

        task.Restore(Key, deleted, done, OrderKey.Between(null, null), Later);
        (task.ColumnId, task.CompletedAt).ShouldBe((done.Id, (DateTimeOffset?)Later));
        task.PullEvents().ShouldHaveSingleItem().ShouldBeOfType<TaskRestored>().ToColumnName.ShouldBe("Done");
    }

    [Fact]
    public void A_task_restored_to_another_column_needs_a_place_there()
    {
        var task = NewTask(isDone: false);
        task.MoveToTrash(Key, DeleterId, Later);

        Should.Throw<ArgumentNullException>(() =>
            task.Restore(Key, new TaskColumn(task.ColumnId, false, "To Do"), new TaskColumn(Guid.NewGuid(), false, "Doing"), null, Later));
    }

    [Fact]
    public void Deleting_permanently_records_the_task_key_and_title()
    {
        var task = NewTask(isDone: false);
        task.PullEvents();

        task.Purge(Key);

        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskPurged(ProjectId, task.Id, "WEB-42", "Pricing page copy"));
    }

    [Fact]
    public void Moving_to_another_column_changes_the_update_time_but_not_the_version()
    {
        var task = NewTask(isDone: false);
        task.PullEvents();
        var from = new TaskColumn(task.ColumnId, false, "To Do");
        var to = new TaskColumn(Guid.NewGuid(), false, "In Progress");
        var key = OrderKey.Between(task.OrderKey, null);

        task.MoveTo(Key, from, to, key, Later);

        (task.ColumnId, task.OrderKey, task.UpdatedAt).ShouldBe((to.Id, key, Later));
        (task.Version, task.Revision).ShouldBe((1, 2L));
        task.CompletedAt.ShouldBeNull();
        task.PullEvents().ShouldHaveSingleItem()
            .ShouldBe(new TaskMoved(ProjectId, task.Id, "WEB-42", "Pricing page copy", from.Id, "To Do", to.Id, "In Progress"));
    }

    [Fact]
    public void Reordering_within_the_column_keeps_the_update_time()
    {
        var task = NewTask(isDone: false);
        var column = new TaskColumn(task.ColumnId, false, "To Do");

        task.MoveTo(Key, column, column, OrderKey.Between(task.OrderKey, null), Later);

        task.UpdatedAt.ShouldBe(TestData.Now);
        task.Revision.ShouldBe(2L);
    }

    [Fact]
    public void Entering_the_done_column_completes_the_task_and_leaving_it_clears_the_time()
    {
        var task = NewTask(isDone: false);
        var open = new TaskColumn(task.ColumnId, false, "To Do");
        var done = new TaskColumn(Guid.NewGuid(), true, "Done");

        task.MoveTo(Key, open, done, task.OrderKey, Later);
        task.CompletedAt.ShouldBe(Later);

        task.MoveTo(Key, done, done, OrderKey.Between(task.OrderKey, null), Later.AddHours(1));
        task.CompletedAt.ShouldBe(Later);

        task.MoveTo(Key, done, open, task.OrderKey, Later.AddHours(2));
        task.CompletedAt.ShouldBeNull();
    }

    [Fact]
    public void A_move_must_start_in_the_tasks_column()
    {
        var task = NewTask(isDone: false);
        var elsewhere = new TaskColumn(Guid.NewGuid(), false, "Elsewhere");

        Should.Throw<ArgumentException>(() => task.MoveTo(Key, elsewhere, elsewhere, task.OrderKey, Later));
    }

    [Fact]
    public void Rebalancing_changes_the_key_and_the_revision_only()
    {
        var task = NewTask(isDone: false);
        task.PullEvents();

        task.Rebalance(OrderKey.Between(task.OrderKey, null));

        (task.Version, task.Revision, task.UpdatedAt).ShouldBe((1, 2L, TestData.Now));
        task.PullEvents().ShouldBeEmpty();
    }

    private static DateTimeOffset Later => TestData.Now.AddHours(1);

    private static TaskItem NewTask(bool isDone, string description = "", DateTimeOffset? dueAt = null) =>
        TaskItem.Create(
            Guid.NewGuid(),
            ProjectId,
            Key,
            new TaskColumn(Guid.NewGuid(), isDone, isDone ? "Done" : "To Do"),
            OrderKey.Between(null, null),
            new TaskFields(TaskTitle.Create("Pricing page copy"), MarkdownText.Create(description, TaskItem.DescriptionMaxLength), TaskPriority.Normal, dueAt),
            Guid.NewGuid(),
            TestData.Now);

    private static TaskFieldEdits Edits(
        TaskTitle? title = null,
        MarkdownText? description = null,
        TaskPriority? priority = null,
        DueDateEdit? dueAt = null) => new(title, description, priority, dueAt);

    /// <summary>Records compare lists by reference; the changes are compared item by item.</summary>
    private sealed class TaskUpdatedComparer : IEqualityComparer<IDomainEvent>
    {
        public bool Equals(IDomainEvent? x, IDomainEvent? y) =>
            x is TaskUpdated left && y is TaskUpdated right
            && left with { Changes = [] } == right with { Changes = [] }
            && left.Changes.SequenceEqual(right.Changes);

        public int GetHashCode(IDomainEvent obj) => obj.GetType().GetHashCode();
    }
}
