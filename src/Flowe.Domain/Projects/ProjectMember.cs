// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Projects;

/// <summary>A user's membership in a project, with their project role (requirements §7.4).</summary>
public sealed class ProjectMember
{
    /// <summary>For EF Core, which sets the properties itself.</summary>
    private ProjectMember()
    {
    }

    internal ProjectMember(Guid userId, Guid roleId, DateTimeOffset joinedAt)
    {
        UserId = userId;
        RoleId = roleId;
        JoinedAt = joinedAt;
    }

    public Guid UserId { get; private set; }

    public Guid RoleId { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }

    internal void ChangeRole(Guid roleId) => RoleId = roleId;
}
