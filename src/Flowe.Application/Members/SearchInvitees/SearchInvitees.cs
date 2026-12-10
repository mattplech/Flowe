// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Requests;

namespace Flowe.Application.Members.SearchInvitees;

/// <summary>
/// Finds active users to invite by username or display name (requirements §7.4), marking those who
/// are members already or have a pending invitation. Part of inviting, so it is a membership
/// operation, available in the browser only (requirements §6.10).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="Text">What the username or display name contains, regardless of letter case.</param>
/// <remarks>The length attribute only publishes the limit in the OpenAPI document; the validator checks it.</remarks>
public sealed record SearchInvitees(string ProjectKeyOrId, [property: Length(SearchInvitees.TextMinLength, SearchInvitees.TextMaxLength)] string Text)
    : IQuery<IReadOnlyList<Invitee>>, IProjectRequest
{
    public const int TextMinLength = 1;

    /// <summary>The length limit of search text (architecture: Limits).</summary>
    public const int TextMaxLength = 200;

    /// <summary>The most users one search returns; more precise text finds the rest.</summary>
    public const int MaxResults = 20;

    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
