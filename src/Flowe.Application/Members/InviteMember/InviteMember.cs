// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Members.InviteMember;

/// <summary>
/// Invites an active user to the project with a role ranked below the inviter's (requirements §7.3,
/// §7.4). The user becomes a member only by accepting.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="Invitation">Whom to invite, and with which role.</param>
public sealed record InviteMember(string ProjectKeyOrId, NewInvitation Invitation) : ICommand<PendingInvitation>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}

/// <summary>An invitation to send.</summary>
/// <param name="UserId">The user to invite, who must be active, not a member and not invited already.</param>
/// <param name="Role">The role offered; Viewer when left out (requirements §7.4).</param>
public sealed record NewInvitation(Guid UserId, RoleName? Role);
