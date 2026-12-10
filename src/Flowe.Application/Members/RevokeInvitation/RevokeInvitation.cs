// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Members.RevokeInvitation;

/// <summary>
/// Revokes a pending invitation that offers a role ranked below the actor's (requirements §7.3,
/// §7.4). The web app asks for confirmation first (requirements §8.11).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="InvitationId">The invitation, which must belong to the project.</param>
public sealed record RevokeInvitation(string ProjectKeyOrId, Guid InvitationId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
