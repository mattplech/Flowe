// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Projects;

/// <summary>
/// A project: its fields and its members (requirements §7.1, §7.4). Its columns and tasks are
/// aggregates of their own, so work on the board never locks the project (ADR 0007). Every project
/// has exactly one Owner.
/// </summary>
public sealed class Project : AggregateRoot
{
    public const int DescriptionMaxLength = 20_000;

    private readonly List<ProjectMember> _members = [];
    private readonly List<ProjectInvitation> _invitations = [];

    /// <summary>For EF Core, which sets the properties itself.</summary>
    private Project()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Set when the project is created and never changed (requirements §7.1).</summary>
    public ProjectKey Key { get; private set; } = null!;

    public ProjectName Name { get; private set; } = null!;

    public MarkdownText Description { get; private set; } = MarkdownText.Empty;

    public PaletteColor Color { get; private set; }

    public Guid CreatedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Increases with every change to the name or description, for conflict detection (ADR 0007).</summary>
    public int Version { get; private set; }

    /// <summary>Increases with every change, for ordering live updates (ADR 0007).</summary>
    public long Revision { get; private set; }

    public IReadOnlyList<ProjectMember> Members => _members;

    /// <summary>Pending invitations; accepted, declined and revoked ones are gone (requirements §7.4).</summary>
    public IReadOnlyList<ProjectInvitation> Invitations => _invitations;

    /// <summary>A new project, whose creator becomes its Owner (requirements §7.1).</summary>
    public static Project Create(
        Guid id,
        ProjectKey key,
        ProjectName name,
        MarkdownText description,
        PaletteColor color,
        Guid creatorId,
        DateTimeOffset now)
    {
        var project = new Project
        {
            Id = id,
            Key = key,
            Name = name,
            Description = description,
            Color = color,
            CreatedBy = creatorId,
            CreatedAt = now,
            Version = 1,
            Revision = 1,
        };
        project._members.Add(new ProjectMember(creatorId, ProjectRole.Owner.Id, now));
        project.Raise(new ProjectCreated(id, key.Value, name.Value));
        return project;
    }

    public static DomainError MemberNotFound { get; } =
        new("member.not_found", "This person isn't a member of the project.");

    public static DomainError InvitationNotFound { get; } =
        new("invitation.not_found", "There is no such invitation. It may have been accepted, declined or revoked.");

    public static DomainError AlreadyMember { get; } =
        new("member.already_member", "This person is already a member of the project.");

    public static DomainError AlreadyInvited { get; } =
        new("invitation.already_pending", "This person already has a pending invitation to the project.");

    public static DomainError RankNotAllowed { get; } = new(
        "member.rank_not_allowed",
        "You can only invite, change or remove people ranked below you, and only offer roles ranked below your own.");

    public static DomainError OwnerCannotLeave { get; } =
        new("member.owner_cannot_leave", "The Owner can't leave the project. Transfer the ownership first.");

    public ProjectMember? FindMember(Guid userId) => _members.Find(member => member.UserId == userId);

    /// <summary>
    /// Invites a user with the role they get by accepting (requirements §7.4). Members can't be
    /// invited, a user has at most one pending invitation per project, and the role must rank below
    /// the inviter's (requirements §7.3).
    /// </summary>
    /// <param name="invitationId">The new invitation's ID.</param>
    /// <param name="actingRole">The inviter's role in the project, whose rank bounds the offered role.</param>
    /// <param name="inviterId">The inviter.</param>
    /// <param name="userId">The invited user, whom the caller has checked to be an active user.</param>
    /// <param name="role">The offered role.</param>
    /// <param name="now">The time of the invitation.</param>
    public DomainResult Invite(Guid invitationId, ProjectRole actingRole, Guid inviterId, Guid userId, ProjectRole role, DateTimeOffset now)
    {
        if (FindMember(userId) is not null)
        {
            return AlreadyMember;
        }

        if (_invitations.Exists(invitation => invitation.UserId == userId))
        {
            return AlreadyInvited;
        }

        if (role.Rank >= actingRole.Rank)
        {
            return RankNotAllowed;
        }

        _invitations.Add(new ProjectInvitation(invitationId, userId, role.Id, inviterId, now));
        Revision++;
        Raise(new MemberInvited(Id, invitationId, userId, role.Id));
        return DomainResult.Success;
    }

    /// <summary>Changes the role a pending invitation offers; both roles must rank below the actor's (requirements §7.3, §7.4).</summary>
    public DomainResult ChangeInvitationRole(Guid invitationId, ProjectRole actingRole, ProjectRole role)
    {
        if (FindInvitation(invitationId) is not { } invitation)
        {
            return InvitationNotFound;
        }

        var current = ProjectRole.ById(invitation.RoleId);
        if (current.Rank >= actingRole.Rank || role.Rank >= actingRole.Rank)
        {
            return RankNotAllowed;
        }

        if (current.Id == role.Id)
        {
            return DomainResult.Success;
        }

        invitation.ChangeRole(role.Id);
        Revision++;
        Raise(new InvitationRoleChanged(Id, invitation.Id, invitation.UserId, current.Id, role.Id));
        return DomainResult.Success;
    }

    /// <summary>Revokes a pending invitation that offers a role below the actor's (requirements §7.3, §7.4).</summary>
    public DomainResult RevokeInvitation(Guid invitationId, ProjectRole actingRole)
    {
        if (FindInvitation(invitationId) is not { } invitation)
        {
            return InvitationNotFound;
        }

        if (ProjectRole.ById(invitation.RoleId).Rank >= actingRole.Rank)
        {
            return RankNotAllowed;
        }

        _invitations.Remove(invitation);
        Revision++;
        Raise(new InvitationRevoked(Id, invitation.Id, invitation.UserId));
        return DomainResult.Success;
    }

    /// <summary>The invited user accepts and becomes a member with the offered role (requirements §7.4).</summary>
    /// <param name="invitationId">The invitation, which must be the user's own.</param>
    /// <param name="userId">The user accepting it.</param>
    /// <param name="now">When the user joins.</param>
    public DomainResult AcceptInvitation(Guid invitationId, Guid userId, DateTimeOffset now)
    {
        if (FindInvitation(invitationId) is not { } invitation || invitation.UserId != userId)
        {
            return InvitationNotFound;
        }

        _invitations.Remove(invitation);
        _members.Add(new ProjectMember(userId, invitation.RoleId, now));
        Revision++;
        Raise(new InvitationAccepted(Id, invitation.Id, userId, invitation.RoleId));
        return DomainResult.Success;
    }

    /// <summary>The invited user declines, which removes the invitation without a notification (requirements §7.4).</summary>
    public DomainResult DeclineInvitation(Guid invitationId, Guid userId)
    {
        if (FindInvitation(invitationId) is not { } invitation || invitation.UserId != userId)
        {
            return InvitationNotFound;
        }

        _invitations.Remove(invitation);
        Revision++;
        Raise(new InvitationDeclined(Id, invitation.Id, userId));
        return DomainResult.Success;
    }

    /// <summary>
    /// Gives a member another role. The member and the new role must both rank below the actor
    /// (requirements §7.3), so nobody changes their own role and the Owner role is never given
    /// this way: only ownership transfer gives it.
    /// </summary>
    /// <returns>The member's previous role.</returns>
    public DomainResult<ProjectRole> ChangeMemberRole(Guid userId, ProjectRole actingRole, ProjectRole role)
    {
        if (FindMember(userId) is not { } member)
        {
            return MemberNotFound;
        }

        var current = ProjectRole.ById(member.RoleId);
        if (current.Rank >= actingRole.Rank || role.Rank >= actingRole.Rank)
        {
            return RankNotAllowed;
        }

        if (current.Id != role.Id)
        {
            member.ChangeRole(role.Id);
            Revision++;
            Raise(new MemberRoleChanged(Id, userId, current.Id, role.Id));
        }

        return current;
    }

    /// <summary>Removes a member ranked below the actor (requirements §7.3); the Owner never is.</summary>
    public DomainResult RemoveMember(Guid userId, ProjectRole actingRole)
    {
        if (FindMember(userId) is not { } member)
        {
            return MemberNotFound;
        }

        if (ProjectRole.ById(member.RoleId).Rank >= actingRole.Rank)
        {
            return RankNotAllowed;
        }

        _members.Remove(member);
        Revision++;
        Raise(new MemberRemoved(Id, userId, member.RoleId));
        return DomainResult.Success;
    }

    /// <summary>A member leaves the project. The Owner can't, until they transfer the ownership (requirements §7.3, §7.4).</summary>
    public DomainResult Leave(Guid userId)
    {
        if (FindMember(userId) is not { } member)
        {
            return MemberNotFound;
        }

        if (member.RoleId == ProjectRole.Owner.Id)
        {
            return OwnerCannotLeave;
        }

        _members.Remove(member);
        Revision++;
        Raise(new MemberLeft(Id, userId));
        return DomainResult.Success;
    }

    private ProjectInvitation? FindInvitation(Guid invitationId) => _invitations.Find(invitation => invitation.Id == invitationId);
}
