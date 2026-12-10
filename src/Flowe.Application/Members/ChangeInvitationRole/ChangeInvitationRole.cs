// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Members.ChangeInvitationRole;

/// <summary>Changes the role a pending invitation offers, within the rank rules (requirements §7.3, §7.4).</summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="InvitationId">The invitation, which must belong to the project.</param>
/// <param name="Change">The new role.</param>
public sealed record ChangeInvitationRole(string ProjectKeyOrId, Guid InvitationId, RoleChange Change)
    : ICommand<PendingInvitation>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}

/// <summary>A new role for a member or an invitation; it must rank below the actor's own.</summary>
public sealed record RoleChange(RoleName Role);
