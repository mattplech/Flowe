// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Projects;

namespace Flowe.Domain.Tests.Projects;

/// <summary>Requirements §7.3 and §7.4: invitations, role changes, removals, leaving and the rank rules.</summary>
public sealed class MembershipTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid AdminId = Guid.NewGuid();
    private static readonly Guid MemberId = Guid.NewGuid();
    private static readonly Guid ViewerId = Guid.NewGuid();

    [Fact]
    public void An_invited_user_becomes_a_member_only_by_accepting()
    {
        var project = NewProject();
        var userId = Guid.NewGuid();
        var invitationId = Guid.NewGuid();

        project.Invite(invitationId, ProjectRole.Admin, AdminId, userId, ProjectRole.Member, Now).IsSuccess.ShouldBeTrue();

        project.FindMember(userId).ShouldBeNull();
        project.Invitations.ShouldHaveSingleItem().RoleId.ShouldBe(ProjectRole.Member.Id);
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(new MemberInvited(project.Id, invitationId, userId, ProjectRole.Member.Id));

        project.AcceptInvitation(invitationId, userId, Now).IsSuccess.ShouldBeTrue();

        project.FindMember(userId)!.RoleId.ShouldBe(ProjectRole.Member.Id);
        project.Invitations.ShouldBeEmpty();
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(new InvitationAccepted(project.Id, invitationId, userId, ProjectRole.Member.Id));
    }

    [Fact]
    public void Only_the_invited_user_answers_an_invitation()
    {
        var project = NewProject();
        var invitationId = Guid.NewGuid();
        project.Invite(invitationId, ProjectRole.Owner, OwnerId, Guid.NewGuid(), ProjectRole.Viewer, Now);

        project.AcceptInvitation(invitationId, Guid.NewGuid(), Now).Error.ShouldBe(Project.InvitationNotFound);
        project.DeclineInvitation(invitationId, Guid.NewGuid()).Error.ShouldBe(Project.InvitationNotFound);
        project.Invitations.Count.ShouldBe(1);
    }

    [Fact]
    public void Declining_removes_the_invitation_and_the_user_can_be_invited_again()
    {
        var project = NewProject();
        var userId = Guid.NewGuid();
        var invitationId = Guid.NewGuid();
        project.Invite(invitationId, ProjectRole.Owner, OwnerId, userId, ProjectRole.Viewer, Now);

        project.DeclineInvitation(invitationId, userId).IsSuccess.ShouldBeTrue();

        project.Invitations.ShouldBeEmpty();
        project.FindMember(userId).ShouldBeNull();
        project.Invite(Guid.NewGuid(), ProjectRole.Owner, OwnerId, userId, ProjectRole.Viewer, Now).IsSuccess.ShouldBeTrue();
    }

    [Fact]
    public void Members_and_users_with_a_pending_invitation_can_not_be_invited()
    {
        var project = NewProject();
        var userId = Guid.NewGuid();
        project.Invite(Guid.NewGuid(), ProjectRole.Owner, OwnerId, userId, ProjectRole.Viewer, Now);

        project.Invite(Guid.NewGuid(), ProjectRole.Owner, OwnerId, userId, ProjectRole.Member, Now).Error.ShouldBe(Project.AlreadyInvited);
        project.Invite(Guid.NewGuid(), ProjectRole.Owner, OwnerId, MemberId, ProjectRole.Viewer, Now).Error.ShouldBe(Project.AlreadyMember);
    }

    [Theory]
    [InlineData("Owner", "Admin", true)]
    [InlineData("Owner", "Viewer", true)]
    [InlineData("Admin", "Member", true)]
    [InlineData("Admin", "Admin", false)]
    [InlineData("Admin", "Owner", false)]
    [InlineData("Owner", "Owner", false)]
    public void Only_roles_ranked_below_the_inviters_can_be_offered(string inviter, string offered, bool allowed)
    {
        var project = NewProject();

        var result = project.Invite(Guid.NewGuid(), Role(inviter), OwnerId, Guid.NewGuid(), Role(offered), Now);

        result.Error.ShouldBe(allowed ? null : Project.RankNotAllowed);
    }

    [Fact]
    public void An_Admin_can_neither_change_nor_revoke_an_invitation_that_offers_Admin()
    {
        var project = NewProject();
        var invitationId = Guid.NewGuid();
        project.Invite(invitationId, ProjectRole.Owner, OwnerId, Guid.NewGuid(), ProjectRole.Admin, Now);

        project.ChangeInvitationRole(invitationId, ProjectRole.Admin, ProjectRole.Viewer).Error.ShouldBe(Project.RankNotAllowed);
        project.RevokeInvitation(invitationId, ProjectRole.Admin).Error.ShouldBe(Project.RankNotAllowed);
        project.RevokeInvitation(invitationId, ProjectRole.Owner).IsSuccess.ShouldBeTrue();
        project.Invitations.ShouldBeEmpty();
    }

    [Fact]
    public void Changing_an_invitations_role_records_the_change()
    {
        var project = NewProject();
        var userId = Guid.NewGuid();
        var invitationId = Guid.NewGuid();
        project.Invite(invitationId, ProjectRole.Admin, AdminId, userId, ProjectRole.Viewer, Now);
        project.PullEvents();

        project.ChangeInvitationRole(invitationId, ProjectRole.Admin, ProjectRole.Member).IsSuccess.ShouldBeTrue();

        project.Invitations[0].RoleId.ShouldBe(ProjectRole.Member.Id);
        project.PullEvents().ShouldHaveSingleItem()
            .ShouldBe(new InvitationRoleChanged(project.Id, invitationId, userId, ProjectRole.Viewer.Id, ProjectRole.Member.Id));
    }

    [Fact]
    public void An_Admin_changes_the_roles_of_members_ranked_below_them_to_roles_ranked_below_theirs()
    {
        var project = NewProject();

        var changed = project.ChangeMemberRole(MemberId, ProjectRole.Admin, ProjectRole.Viewer);

        changed.Value.ShouldBe(ProjectRole.Member);
        project.FindMember(MemberId)!.RoleId.ShouldBe(ProjectRole.Viewer.Id);
        project.PullEvents().ShouldHaveSingleItem()
            .ShouldBe(new MemberRoleChanged(project.Id, MemberId, ProjectRole.Member.Id, ProjectRole.Viewer.Id));
        project.ChangeMemberRole(ViewerId, ProjectRole.Admin, ProjectRole.Admin).Error.ShouldBe(Project.RankNotAllowed);
        project.ChangeMemberRole(AdminId, ProjectRole.Admin, ProjectRole.Member).Error.ShouldBe(Project.RankNotAllowed);
        project.ChangeMemberRole(OwnerId, ProjectRole.Admin, ProjectRole.Member).Error.ShouldBe(Project.RankNotAllowed);
    }

    [Fact]
    public void Only_the_Owner_makes_someone_an_Admin_and_nobody_makes_someone_the_Owner()
    {
        var project = NewProject();

        project.ChangeMemberRole(MemberId, ProjectRole.Owner, ProjectRole.Admin).IsSuccess().ShouldBeTrue();
        project.ChangeMemberRole(ViewerId, ProjectRole.Owner, ProjectRole.Owner).Error.ShouldBe(Project.RankNotAllowed);
        project.Members.Count(member => member.RoleId == ProjectRole.Owner.Id).ShouldBe(1);
    }

    [Fact]
    public void Members_are_removed_only_by_someone_ranked_above_them()
    {
        var project = NewProject();

        project.RemoveMember(AdminId, ProjectRole.Admin).Error.ShouldBe(Project.RankNotAllowed);
        project.RemoveMember(OwnerId, ProjectRole.Owner).Error.ShouldBe(Project.RankNotAllowed);
        project.RemoveMember(Guid.NewGuid(), ProjectRole.Owner).Error.ShouldBe(Project.MemberNotFound);
        project.RemoveMember(ViewerId, ProjectRole.Admin).IsSuccess.ShouldBeTrue();

        project.FindMember(ViewerId).ShouldBeNull();
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(new MemberRemoved(project.Id, ViewerId, ProjectRole.Viewer.Id));
    }

    [Fact]
    public void Any_member_but_the_Owner_can_leave()
    {
        var project = NewProject();

        project.Leave(OwnerId).Error.ShouldBe(Project.OwnerCannotLeave);
        project.Leave(AdminId).IsSuccess.ShouldBeTrue();

        project.FindMember(AdminId).ShouldBeNull();
        project.PullEvents().ShouldHaveSingleItem().ShouldBe(new MemberLeft(project.Id, AdminId));
    }

    private static ProjectRole Role(string name) => ProjectRole.BuiltIn.Single(role => role.Name == name);

    /// <summary>A project with an Owner, an Admin, a Member and a Viewer, who join through invitations.</summary>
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
        foreach (var (userId, role) in new[] { (AdminId, ProjectRole.Admin), (MemberId, ProjectRole.Member), (ViewerId, ProjectRole.Viewer) })
        {
            var invitationId = Guid.NewGuid();
            project.Invite(invitationId, ProjectRole.Owner, OwnerId, userId, role, Now);
            project.AcceptInvitation(invitationId, userId, Now);
        }

        project.PullEvents();
        return project;
    }
}

internal static class DomainResultOfExtensions
{
    public static bool IsSuccess<T>(this DomainResult<T> result)
        where T : class => result.Error is null;
}
