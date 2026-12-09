// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Members.ListProjectInvitations;

/// <summary>
/// The project's pending invitations (requirements §7.4), which only users with ManageMembers see.
/// A small list, returned whole.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record ListProjectInvitations(string ProjectKeyOrId) : IQuery<IReadOnlyList<PendingInvitation>>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
