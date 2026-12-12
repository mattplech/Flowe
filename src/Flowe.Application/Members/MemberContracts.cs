// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Projects;

namespace Flowe.Application.Members;

/// <summary>A member of a project (requirements §7.4).</summary>
/// <param name="Id">The user's ID.</param>
/// <param name="Username">The username, shown next to the display name where telling people apart matters (requirements §6.1).</param>
/// <param name="DisplayName">The display name.</param>
/// <param name="Avatar">The avatar, if the user has one.</param>
/// <param name="Role">The member's project role.</param>
/// <param name="CanBeAssigned">Whether the role lets the member be assigned to tasks; Viewers can't be (requirements §8.3).</param>
/// <param name="JoinedAt">When the user became a member.</param>
public sealed record MemberSummary(
    Guid Id,
    string Username,
    string DisplayName,
    Avatar? Avatar,
    RoleName Role,
    bool CanBeAssigned,
    DateTimeOffset JoinedAt);

/// <summary>A pending invitation to a project, as users with ManageMembers see it (requirements §7.4).</summary>
/// <param name="Id">The invitation's ID.</param>
/// <param name="User">The invited user.</param>
/// <param name="Role">The role the user gets by accepting.</param>
/// <param name="InvitedBy">Who sent the invitation.</param>
/// <param name="InvitedAt">When it was sent.</param>
public sealed record PendingInvitation(Guid Id, Person User, RoleName Role, UserSummary InvitedBy, DateTimeOffset InvitedAt);

/// <summary>A user found when searching for someone to invite, and whether they can be.</summary>
/// <param name="User">The user.</param>
/// <param name="Status">Whether the user can be invited, is a member already or has a pending invitation.</param>
public sealed record Invitee(Person User, InviteeStatus Status);

/// <summary>Whether a user found by the search can be invited (requirements §7.4).</summary>
public enum InviteeStatus
{
    Available,
    Member,
    Invited,
}

/// <summary>One of the signed-in user's own pending invitations (requirements §7.4, §13.8).</summary>
/// <param name="Id">The invitation's ID, to accept or decline it.</param>
/// <param name="Project">The project the user is invited to.</param>
/// <param name="Role">The role the user gets by accepting.</param>
/// <param name="InvitedBy">Who sent the invitation.</param>
/// <param name="InvitedAt">When it was sent.</param>
public sealed record OwnInvitation(Guid Id, InvitedProject Project, RoleName Role, UserSummary InvitedBy, DateTimeOffset InvitedAt);

/// <summary>The project of an invitation, as far as the invited user may see it before accepting.</summary>
/// <param name="Id">The project's internal ID.</param>
/// <param name="Key">The project key.</param>
/// <param name="Name">The project's name.</param>
/// <param name="Color">The color its icon is drawn in.</param>
/// <param name="Tags">The project tags, in the order they were created (requirements §13.8).</param>
public sealed record InvitedProject(Guid Id, string Key, string Name, Color Color, IReadOnlyList<ProjectTagSummary> Tags);
