// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Members.ListMembers;

/// <summary>
/// The project's members with their roles, highest role first (requirements §7.4). Every member
/// sees them; a small list, returned whole (requirements §11).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
public sealed record ListMembers(string ProjectKeyOrId) : IQuery<IReadOnlyList<MemberSummary>>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
