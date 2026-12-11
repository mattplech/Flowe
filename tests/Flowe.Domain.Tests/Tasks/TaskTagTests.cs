// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Ordering;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;
using Flowe.Domain.Tasks;

namespace Flowe.Domain.Tests.Tasks;

/// <summary>Requirements §8.6: adding and removing a task's tags, how many, and that a list that wasn't loaded can't change.</summary>
public sealed class TaskTagTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly TaskKey Key = TaskKey.Of(ProjectKey.Create("WEB"), 7);
    private static readonly DateTimeOffset Later = TestData.Now.AddHours(1);

    [Fact]
    public void Adding_a_tag_changes_the_task_but_not_its_version()
    {
        var task = NewTask();
        var tag = NewTag("Design");

        task.AddTag(Key, tag, Later).IsSuccess.ShouldBeTrue();

        task.Tags.ShouldHaveSingleItem().TagId.ShouldBe(tag.Id);
        (task.UpdatedAt, task.Revision, task.Version).ShouldBe((Later, 2L, 1));
        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskTagAdded(ProjectId, task.Id, "WEB-7", "Pricing page copy", tag.Id, "Design"));
    }

    [Fact]
    public void Adding_a_tag_twice_changes_nothing()
    {
        var task = NewTask();
        var tag = NewTag("Design");
        task.AddTag(Key, tag, Later);
        task.PullEvents();

        task.AddTag(Key, tag, Later.AddHours(1)).IsSuccess.ShouldBeTrue();

        task.Tags.Count.ShouldBe(1);
        task.UpdatedAt.ShouldBe(Later);
        task.PullEvents().ShouldBeEmpty();
    }

    [Fact]
    public void A_task_has_at_most_20_tags()
    {
        var task = NewTask();
        for (var i = 0; i < TaskItem.MaxTags; i++)
        {
            task.AddTag(Key, NewTag($"Tag {i}"), Later).IsSuccess.ShouldBeTrue();
        }

        task.AddTag(Key, NewTag("One more"), Later).Error.ShouldBe(TaskItem.TagLimitReached);
    }

    [Fact]
    public void A_tag_of_another_project_is_a_programming_error()
    {
        var other = new TagCatalog(Guid.NewGuid(), []).Add(Guid.NewGuid(), TagName.Create("Design"), PaletteColor.Blue, TestData.Now).Value!;

        Should.Throw<ArgumentException>(() => NewTask().AddTag(Key, other, Later));
    }

    [Fact]
    public void Removing_a_tag_changes_the_task_and_removing_one_it_does_not_have_changes_nothing()
    {
        var task = NewTask();
        var tag = NewTag("Design");
        task.AddTag(Key, tag, Later);
        task.PullEvents();

        task.RemoveTag(Key, Guid.NewGuid(), "Other", Later);
        task.PullEvents().ShouldBeEmpty();

        task.RemoveTag(Key, tag.Id, "Design", Later.AddHours(1));

        task.Tags.ShouldBeEmpty();
        task.UpdatedAt.ShouldBe(Later.AddHours(1));
        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskTagRemoved(ProjectId, task.Id, "WEB-7", "Pricing page copy", tag.Id, "Design"));
    }

    [Fact]
    public void Tags_that_were_not_loaded_can_not_be_changed()
    {
        // As EF Core creates a task it loads without its tags.
        var task = (TaskItem)Activator.CreateInstance(typeof(TaskItem), nonPublic: true)!;

        Should.Throw<InvalidOperationException>(() => task.AddTag(Key, NewTag("Design"), Later));
        Should.Throw<InvalidOperationException>(() => task.RemoveTag(Key, Guid.NewGuid(), "Design", Later));

        task.TagsWereLoaded();
        task.RemoveTag(Key, Guid.NewGuid(), "Design", Later);
    }

    private static Tag NewTag(string name) =>
        new TagCatalog(ProjectId, []).Add(Guid.NewGuid(), TagName.Create(name), PaletteColor.Blue, TestData.Now).Value!;

    private static TaskItem NewTask()
    {
        var task = TaskItem.Create(
            Guid.NewGuid(),
            ProjectId,
            Key,
            new TaskColumn(Guid.NewGuid(), false, "To Do"),
            OrderKey.Between(null, null),
            new TaskFields(TaskTitle.Create("Pricing page copy"), MarkdownText.Empty, TaskPriority.Normal, null),
            Guid.NewGuid(),
            TestData.Now);
        task.PullEvents();
        return task;
    }
}
