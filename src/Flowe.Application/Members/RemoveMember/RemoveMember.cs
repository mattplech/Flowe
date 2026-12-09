// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Members.RemoveMember;

/// <summary>
/// Removes a member ranked below the actor, with their task assignments (requirements §7.3, §7.4).
/// The web app asks for confirmation first (requirements §8.11).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="UserId">The member.</param>
public sealed record RemoveMember(string ProjectKeyOrId, Guid UserId) : ICommand<Unit>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
