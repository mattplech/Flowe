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

    [Fact]
    public void A_new_task_has_version_1_and_is_updated_when_created()
    {
        var task = NewTask(isDone: false);

        (task.Number, task.Version, task.Revision).ShouldBe((42L, 1, 1L));
        task.UpdatedAt.ShouldBe(TestData.Now);
        task.CompletedAt.ShouldBeNull();
        task.DeletedAt.ShouldBeNull();
        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskCreated(ProjectId, task.Id, "WEB-42", "Pricing page copy", task.ColumnId));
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
        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskUpdated(ProjectId, task.Id, "WEB-42",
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
    public void Deleting_records_the_task_key_and_title()
    {
        var task = NewTask(isDone: false);
        task.PullEvents();

        task.Delete(Key);

        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskDeleted(ProjectId, task.Id, "WEB-42", "Pricing page copy"));
    }

    private static DateTimeOffset Later => TestData.Now.AddHours(1);

    private static TaskItem NewTask(bool isDone, string description = "", DateTimeOffset? dueAt = null) =>
        TaskItem.Create(
            Guid.NewGuid(),
            ProjectId,
            Key,
            new TaskColumn(Guid.NewGuid(), isDone),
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
