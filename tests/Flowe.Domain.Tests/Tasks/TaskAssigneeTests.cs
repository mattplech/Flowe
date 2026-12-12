// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Ordering;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Domain.Tests.Tasks;

/// <summary>Requirements §8.3: who can be assigned, how many, and that a list that wasn't loaded can't change.</summary>
public sealed class TaskAssigneeTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();
    private static readonly TaskKey Key = TaskKey.Of(ProjectKey.Create("WEB"), 7);
    private static readonly DateTimeOffset Later = TestData.Now.AddHours(1);

    [Fact]
    public void Assigning_a_member_changes_the_task()
    {
        var task = NewTask();
        var userId = Guid.NewGuid();

        task.Assign(Key, userId, ProjectRole.Member, Later).IsSuccess.ShouldBeTrue();

        task.Assignees.ShouldHaveSingleItem().UserId.ShouldBe(userId);
        (task.UpdatedAt, task.Revision, task.Version).ShouldBe((Later, 2L, 1));
        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskAssigneeAdded(ProjectId, task.Id, "WEB-7", "Pricing page copy", userId));
    }

    [Fact]
    public void Assigning_someone_twice_changes_nothing()
    {
        var task = NewTask();
        var userId = Guid.NewGuid();
        task.Assign(Key, userId, ProjectRole.Member, Later);
        task.PullEvents();

        task.Assign(Key, userId, ProjectRole.Member, Later.AddHours(1)).IsSuccess.ShouldBeTrue();

        task.Assignees.Count.ShouldBe(1);
        task.UpdatedAt.ShouldBe(Later);
        task.PullEvents().ShouldBeEmpty();
    }

    [Fact]
    public void Viewers_and_people_who_are_not_members_can_not_be_assigned()
    {
        var task = NewTask();

        task.Assign(Key, Guid.NewGuid(), ProjectRole.Viewer, Later).Error.ShouldBe(TaskItem.NotAssignable);
        task.Assign(Key, Guid.NewGuid(), null, Later).Error.ShouldBe(Project.MemberNotFound);
        task.Assignees.ShouldBeEmpty();
    }

    [Fact]
    public void A_task_has_at_most_20_assignees()
    {
        var task = NewTask();
        for (var i = 0; i < TaskItem.MaxAssignees; i++)
        {
            task.Assign(Key, Guid.NewGuid(), ProjectRole.Member, Later).IsSuccess.ShouldBeTrue();
        }

        task.Assign(Key, Guid.NewGuid(), ProjectRole.Admin, Later).Error.ShouldBe(TaskItem.AssigneeLimitReached);
    }

    [Fact]
    public void Unassigning_removes_the_assignee_and_unassigning_someone_else_changes_nothing()
    {
        var task = NewTask();
        var userId = Guid.NewGuid();
        task.Assign(Key, userId, ProjectRole.Member, Later);
        task.PullEvents();

        task.Unassign(Key, Guid.NewGuid(), Later);
        task.PullEvents().ShouldBeEmpty();

        task.Unassign(Key, userId, Later.AddHours(1));

        task.Assignees.ShouldBeEmpty();
        task.UpdatedAt.ShouldBe(Later.AddHours(1));
        task.PullEvents().ShouldHaveSingleItem().ShouldBe(new TaskAssigneeRemoved(ProjectId, task.Id, "WEB-7", "Pricing page copy", userId));
    }

    [Fact]
    public void Assignees_that_were_not_loaded_can_not_be_changed()
    {
        // As EF Core creates a task it loads without its assignees.
        var task = (TaskItem)Activator.CreateInstance(typeof(TaskItem), nonPublic: true)!;

        Should.Throw<InvalidOperationException>(() => task.Assign(Key, Guid.NewGuid(), ProjectRole.Member, Later));
        Should.Throw<InvalidOperationException>(() => task.Unassign(Key, Guid.NewGuid(), Later));

        task.AssigneesWereLoaded();
        task.Unassign(Key, Guid.NewGuid(), Later);
    }

    [Fact]
    public void Only_roles_that_can_edit_tasks_can_be_assigned() =>
        ProjectRole.BuiltIn.Where(role => role.CanBeAssigned).Select(role => role.Name).ShouldBe(["Owner", "Admin", "Member"]);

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
