// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Projects;

/// <summary>
/// A pending project invitation (requirements §7.4): the invited user becomes a member only by
/// accepting it. It doesn't expire; accepting, declining and revoking remove it.
/// </summary>
public sealed class ProjectInvitation
{
    /// <summary>For EF Core, which sets the properties itself.</summary>
    private ProjectInvitation()
    {
    }

    internal ProjectInvitation(Guid id, Guid userId, Guid roleId, Guid invitedBy, DateTimeOffset invitedAt)
    {
        Id = id;
        UserId = userId;
        RoleId = roleId;
        InvitedBy = invitedBy;
        InvitedAt = invitedAt;
    }

    public Guid Id { get; private set; }

    /// <summary>The invited user.</summary>
    public Guid UserId { get; private set; }

    /// <summary>The role the user gets by accepting, which can be changed while the invitation is pending.</summary>
    public Guid RoleId { get; private set; }

    public Guid InvitedBy { get; private set; }

    public DateTimeOffset InvitedAt { get; private set; }

    internal void ChangeRole(Guid roleId) => RoleId = roleId;
}
