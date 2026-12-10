// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Projects;

namespace Flowe.Domain.Tests.Projects;

/// <summary>Requirements §7.1 and §9.1: the project settings, ownership transfer and deletion.</summary>
public sealed class ProjectSettingsTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid AdminId = Guid.NewGuid();
    private static readonly Guid ViewerId = Guid.NewGuid();

    [Fact]
    public void Editing_the_fields_raises_the_version_and_records_what_changed_without_the_description_text()
    {
        var project = NewProject();

        project.Update(
            ProjectName.Create("Website relaunch"),
            MarkdownText.Create("New *plan*", Project.DescriptionMaxLength),
            PaletteColor.Teal,
            expectedVersion: 1).IsSuccess.ShouldBeTrue();

        project.Name.Value.ShouldBe("Website relaunch");
        project.Description.Value.ShouldBe("New *plan*");
        project.Color.ShouldBe(PaletteColor.Teal);
        project.Version.ShouldBe(2);
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(
            new ProjectUpdated(project.Id, "Website relaunch", "Website", "Website relaunch", true, PaletteColor.Blue, PaletteColor.Teal));
    }

    [Fact]
    public void Fields_left_out_or_unchanged_stay_and_change_nothing()
    {
        var project = NewProject();

        project.Update(ProjectName.Create("Website"), null, PaletteColor.Blue, expectedVersion: null).IsSuccess.ShouldBeTrue();

        project.Version.ShouldBe(1);
        project.PullEvents().ShouldBeEmpty();

        project.Update(null, null, PaletteColor.Rose, expectedVersion: null).IsSuccess.ShouldBeTrue();

        project.Name.Value.ShouldBe("Website");
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(
            new ProjectUpdated(project.Id, "Website", null, null, false, PaletteColor.Blue, PaletteColor.Rose));
    }

    [Fact]
    public void An_edit_made_on_an_older_version_is_a_conflict()
    {
        var project = NewProject();
        project.Update(ProjectName.Create("First"), null, null, expectedVersion: 1);

        project.Update(ProjectName.Create("Second"), null, null, expectedVersion: 1).Error.ShouldBe(Versions.Conflict);

        project.Name.Value.ShouldBe("First");
    }

    [Fact]
    public void Transferring_ownership_makes_the_previous_Owner_an_Admin()
    {
        var project = NewProject();

        project.TransferOwnership(ViewerId).IsSuccess.ShouldBeTrue();

        project.Owner.UserId.ShouldBe(ViewerId);
        project.FindMember(OwnerId)!.RoleId.ShouldBe(ProjectRole.Admin.Id);
        project.Members.Count(member => member.RoleId == ProjectRole.Owner.Id).ShouldBe(1);
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(
            new OwnershipTransferred(project.Id, "Website", OwnerId, ViewerId, ProjectRole.Viewer.Id));
    }

    [Fact]
    public void Ownership_goes_only_to_another_member()
    {
        var project = NewProject();

        project.TransferOwnership(Guid.NewGuid()).Error.ShouldBe(Project.MemberNotFound);
        project.TransferOwnership(OwnerId).Error.ShouldBe(Project.AlreadyOwner);

        project.Owner.UserId.ShouldBe(OwnerId);
        project.PullEvents().ShouldBeEmpty();
    }

    [Fact]
    public void Deleting_records_the_key_the_name_and_the_Owner()
    {
        var project = NewProject();

        project.Delete();

        project.PullEvents().ShouldHaveSingleItem().ShouldBe(new ProjectDeleted(project.Id, "WEB", "Website", OwnerId));
    }

    /// <summary>A project with an Owner, an Admin and a Viewer.</summary>
    private static Project NewProject()
    {
        var project = Project.Create(
            Guid.NewGuid(),
            ProjectKey.Create("WEB"),
            ProjectName.Create("Website"),
            MarkdownText.Empty,
            PaletteColor.Blue,
            OwnerId,
            Now);
        foreach (var (userId, role) in new[] { (AdminId, ProjectRole.Admin), (ViewerId, ProjectRole.Viewer) })
        {
            var invitationId = Guid.NewGuid();
            project.Invite(invitationId, ProjectRole.Owner, OwnerId, userId, role, Now);
            project.AcceptInvitation(invitationId, userId, Now);
        }

        project.PullEvents();
        return project;
    }
}
