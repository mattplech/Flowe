// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Members.ChangeInvitationRole;

namespace Flowe.Application.Members.ChangeMemberRole;

/// <summary>
/// Gives a member ranked below the actor another role ranked below the actor's (requirements §7.3).
/// A role that can't be assigned to tasks, such as Viewer, also removes the member's task
/// assignments; the web app asks for confirmation first (requirements §7.4, §8.11).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="UserId">The member.</param>
/// <param name="Change">The new role.</param>
public sealed record ChangeMemberRole(string ProjectKeyOrId, Guid UserId, RoleChange Change) : ICommand<MemberSummary>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
