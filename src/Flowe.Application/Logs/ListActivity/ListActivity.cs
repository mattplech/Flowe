// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Logs.ListActivity;

/// <summary>
/// A page of the project's activity log, newest first, with its filters (requirements §10.1). The
/// dates are days in the user's time zone, both included.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="User">Only the changes this user made.</param>
/// <param name="Group">Only the actions of this group.</param>
/// <param name="From">Only changes on this day or later.</param>
/// <param name="To">Only changes on this day or earlier.</param>
/// <param name="Cursor">Where the page starts: the previous page's <c>nextCursor</c>.</param>
/// <param name="Limit">The most entries the page holds: 50 when left out, at most 200.</param>
public sealed record ListActivity(
    string ProjectKeyOrId,
    Guid? User = null,
    ActivityGroup? Group = null,
    DateOnly? From = null,
    DateOnly? To = null,
    string? Cursor = null,
    int? Limit = null) : IQuery<ActivityPage>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}
