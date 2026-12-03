// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;
using Flowe.Domain.Common;
using Flowe.Domain.Projects;

namespace Flowe.Domain.Tests.Projects;

/// <summary>Requirements §7.1, §7.2 and §8.2: a new project, its Owner, its first columns and its roles.</summary>
public sealed class ProjectTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 3, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void The_creator_becomes_the_Owner()
    {
        var creatorId = Guid.NewGuid();

        var project = NewProject(creatorId);

        project.Members.ShouldHaveSingleItem().UserId.ShouldBe(creatorId);
        project.Members[0].RoleId.ShouldBe(ProjectRole.Owner.Id);
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(new ProjectCreated(project.Id, "MW", "Marketing Website"));
    }

    [Fact]
    public void A_new_project_starts_with_To_Do_In_Progress_and_Done_last()
    {
        var project = NewProject(Guid.NewGuid());

        var columns = Column.ForNewProject(project.Id, Guid.NewGuid, Now);

        columns.Select(column => column.Name.Value).ShouldBe(["To Do", "In Progress", "Done"]);
        columns.Select(column => column.OrderKey).ShouldBeInOrder();
        columns.Count(column => column.IsDone).ShouldBe(1);
        columns[^1].IsDone.ShouldBeTrue();
        columns.ShouldAllBe(column => column.ProjectId == project.Id);
    }

    [Fact]
    public void The_built_in_roles_have_the_permissions_of_the_requirements()
    {
        ProjectRole.Owner.Permissions.ShouldBe(Enum.GetValues<ProjectPermission>(), ignoreOrder: true);
        ProjectRole.Admin.Has(ProjectPermission.ManageProject).ShouldBeFalse();
        ProjectRole.Admin.Has(ProjectPermission.ManageColumns).ShouldBeTrue();
        ProjectRole.Member.Has(ProjectPermission.ManageTags).ShouldBeTrue();
        ProjectRole.Member.Has(ProjectPermission.ManageColumns).ShouldBeFalse();
        ProjectRole.Viewer.Permissions.ShouldBe([ProjectPermission.View]);
        ProjectRole.BuiltIn.Select(role => role.Rank).ShouldBe([4, 3, 2, 1]);
    }

    private static Project NewProject(Guid creatorId) => Project.Create(
        Guid.NewGuid(),
        ProjectKey.Create("MW"),
        ProjectName.Create("Marketing Website"),
        MarkdownText.Empty,
        PaletteColor.Teal,
        creatorId,
        Now);
}
