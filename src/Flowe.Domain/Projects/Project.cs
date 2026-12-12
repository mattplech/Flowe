// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Domain.Common;
using Flowe.Domain.Tags;

namespace Flowe.Domain.Projects;

/// <summary>
/// A project: its fields, its project tags and its members (requirements §7.1, §7.4). Its columns,
/// tasks and task tags are aggregates of their own, so work on the board never locks the project
/// (ADR 0007). Every project has exactly one Owner.
/// </summary>
public sealed class Project : AggregateRoot
{
    public const int DescriptionMaxLength = 20_000;

    /// <summary>Project tags per project (architecture: Limits).</summary>
    public const int MaxTags = 20;

    private readonly List<ProjectMember> _members = [];
    private readonly List<ProjectInvitation> _invitations = [];
    private readonly List<ProjectTag> _tags = [];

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

    /// <summary>Increases with every change to the name, description or color, for conflict detection (ADR 0007).</summary>
    public int Version { get; private set; }

    /// <summary>Increases with every change, for ordering live updates (ADR 0007).</summary>
    public long Revision { get; private set; }

    public IReadOnlyList<ProjectMember> Members => _members;

    /// <summary>Pending invitations; accepted, declined and revoked ones are gone (requirements §7.4).</summary>
    public IReadOnlyList<ProjectInvitation> Invitations => _invitations;

    /// <summary>The project tags, in the order they were created (requirements §7.1).</summary>
    public IReadOnlyList<ProjectTag> Tags => _tags;

    public static DomainError TagNotFound { get; } =
        new("project_tag.not_found", "The project has no such project tag. It may have been deleted.");

    public static DomainError TagNameTaken { get; } =
        new("project_tag.name_taken", "Another project tag of this project already has this name.");

    public static DomainError TagLimitReached { get; } = new(
        "project_tag.limit_reached",
        string.Create(CultureInfo.InvariantCulture, $"A project can have at most {MaxTags} project tags."));

    /// <summary>A new project, whose creator becomes its Owner (requirements §7.1).</summary>
    /// <param name="id">The project's ID.</param>
    /// <param name="key">Its key, which never changes.</param>
    /// <param name="name">Its name.</param>
    /// <param name="description">Its description.</param>
    /// <param name="color">The color of its icon.</param>
    /// <param name="creatorId">The user who creates it and becomes its Owner.</param>
    /// <param name="now">The time of creation.</param>
    /// <param name="tags">The project tags it starts with, which have passed <see cref="CheckNewTags"/>; creating the project records them.</param>
    /// <param name="newId">Makes the IDs of the project tags.</param>
    public static Project Create(
        Guid id,
        ProjectKey key,
        ProjectName name,
        MarkdownText description,
        PaletteColor color,
        Guid creatorId,
        DateTimeOffset now,
        IReadOnlyList<NewProjectTag>? tags = null,
        Func<Guid>? newId = null)
    {
        tags ??= [];
        if (CheckNewTags(tags) is { } tagError)
        {
            throw new ArgumentException($"Not valid project tags: {tagError.Message}", nameof(tags));
        }

        if (tags.Count > 0 && newId is null)
        {
            throw new ArgumentNullException(nameof(newId), "Project tags need IDs.");
        }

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
        project._tags.AddRange(tags.Select((tag, index) => new ProjectTag(newId!(), index, tag.Name, tag.Color, now)));
        project.Raise(new ProjectCreated(id, key.Value, name.Value));
        return project;
    }

    /// <summary>Whether a new project may start with these project tags: unique names, within the limit.</summary>
    public static DomainError? CheckNewTags(IReadOnlyList<NewProjectTag> tags) =>
        tags.Count > MaxTags ? TagLimitReached
        : tags.Select((tag, index) => tags.Skip(index + 1).Any(other => other.Name.SameAs(tag.Name))).Any(duplicate => duplicate) ? TagNameTaken
        : null;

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

    public static DomainError AlreadyOwner { get; } =
        new("member.already_owner", "This member is already the Owner of the project.");

    public ProjectMember? FindMember(Guid userId) => _members.Find(member => member.UserId == userId);

    /// <summary>The project's one Owner.</summary>
    public ProjectMember Owner => _members.Single(member => member.RoleId == ProjectRole.Owner.Id);

    /// <summary>Changes the name, the description and the color; each may stay as it is (requirements §7.1).</summary>
    /// <param name="name">The new name, or none to keep it.</param>
    /// <param name="description">The new description, or none to keep it; empty clears it.</param>
    /// <param name="color">The new color, or none to keep it.</param>
    /// <param name="expectedVersion">
    /// The version the change was made on. When it is given and the project has changed since, the
    /// change is refused with <see cref="Versions.Conflict"/> (requirements §9.1).
    /// </param>
    public DomainResult Update(ProjectName? name, MarkdownText? description, PaletteColor? color, int? expectedVersion)
    {
        if (expectedVersion is { } expected && expected != Version)
        {
            return Versions.Conflict;
        }

        var renamed = name is not null && name.Value != Name.Value;
        var described = description is not null && description.Value != Description.Value;
        var recolored = color is { } newColor && newColor != Color;
        if (!renamed && !described && !recolored)
        {
            return DomainResult.Success;
        }

        Raise(new ProjectUpdated(
            Id,
            renamed ? name!.Value : Name.Value,
            renamed ? Name.Value : null,
            renamed ? name!.Value : null,
            described,
            recolored ? Color : null,
            recolored ? color : null));
        Name = renamed ? name! : Name;
        Description = described ? description! : Description;
        Color = recolored ? color!.Value : Color;
        Version++;
        Revision++;
        return DomainResult.Success;
    }

    /// <summary>Adds a project tag with a name no other project tag of the project has (requirements §7.1).</summary>
    public DomainResult AddTag(Guid tagId, TagName name, PaletteColor color, DateTimeOffset now)
    {
        if (_tags.Exists(tag => tag.Name.SameAs(name)))
        {
            return TagNameTaken;
        }

        if (_tags.Count >= MaxTags)
        {
            return TagLimitReached;
        }

        _tags.Add(new ProjectTag(tagId, _tags.Count == 0 ? 0 : _tags.Max(tag => tag.Position) + 1, name, color, now));
        Revision++;
        Raise(new ProjectTagCreated(Id, tagId, name.Value));
        return DomainResult.Success;
    }

    /// <summary>Renames or recolors a project tag; either may stay as it is.</summary>
    /// <param name="tagId">The project tag.</param>
    /// <param name="name">The new name, or none to keep it.</param>
    /// <param name="color">The new color, or none to keep it.</param>
    /// <param name="expectedVersion">
    /// The project tag's version the change was made on. When it is given and the project tag has
    /// changed since, the change is refused with <see cref="Versions.Conflict"/> (requirements §9.1).
    /// </param>
    public DomainResult UpdateTag(Guid tagId, TagName? name, PaletteColor? color, int? expectedVersion)
    {
        if (FindTag(tagId) is not { } tag)
        {
            return TagNotFound;
        }

        if (expectedVersion is { } expected && expected != tag.Version)
        {
            return Versions.Conflict;
        }

        var renamed = name is not null && name.Value != tag.Name.Value;
        var recolored = color is { } newColor && newColor != tag.Color;
        if (renamed && _tags.Exists(other => other != tag && other.Name.SameAs(name!)))
        {
            return TagNameTaken;
        }

        if (!renamed && !recolored)
        {
            return DomainResult.Success;
        }

        if (renamed)
        {
            Raise(new ProjectTagRenamed(Id, tag.Id, tag.Name.Value, name!.Value));
            tag.Rename(name);
        }

        if (recolored)
        {
            Raise(new ProjectTagRecolored(Id, tag.Id, tag.Name.Value, tag.Color, color!.Value));
            tag.Recolor(color.Value);
        }

        tag.Changed();
        Revision++;
        return DomainResult.Success;
    }

    /// <summary>
    /// Deletes a project tag for good (requirements §7.1). One that is already gone, deleted by
    /// someone else meanwhile, changes nothing.
    /// </summary>
    public void DeleteTag(Guid tagId)
    {
        if (FindTag(tagId) is not { } tag)
        {
            return;
        }

        _tags.Remove(tag);
        Revision++;
        Raise(new ProjectTagDeleted(Id, tag.Id, tag.Name.Value));
    }

    public ProjectTag? FindTag(Guid tagId) => _tags.Find(tag => tag.Id == tagId);

    /// <summary>
    /// Makes another member the Owner; the previous Owner becomes an Admin (requirements §7.1). The
    /// caller checks the new Owner's project limit first.
    /// </summary>
    public DomainResult TransferOwnership(Guid newOwnerId)
    {
        if (FindMember(newOwnerId) is not { } newOwner)
        {
            return MemberNotFound;
        }

        var previousOwner = Owner;
        if (newOwner == previousOwner)
        {
            return AlreadyOwner;
        }

        // Both rows change in one statement batch; the one-Owner constraint is checked at commit.
        var newOwnerFormerRoleId = newOwner.RoleId;
        previousOwner.ChangeRole(ProjectRole.Admin.Id);
        newOwner.ChangeRole(ProjectRole.Owner.Id);
        Revision++;
        Raise(new OwnershipTransferred(Id, Name.Value, previousOwner.UserId, newOwner.UserId, newOwnerFormerRoleId));
        return DomainResult.Success;
    }

    /// <summary>
    /// Records the deletion of the project, which the repository then carries out with all its
    /// content (requirements §7.1). The key stays retired.
    /// </summary>
    public void Delete() => Raise(new ProjectDeleted(Id, Key.Value, Name.Value, Owner.UserId));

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
