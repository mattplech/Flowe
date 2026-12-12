// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Projects;

/// <summary>
/// A project as Project details and the project settings show it (requirements §7.1).
/// </summary>
/// <param name="Id">The project's internal ID.</param>
/// <param name="Key">The project key, such as <c>WEB</c>; it never changes.</param>
/// <param name="Name">The project's name.</param>
/// <param name="Description">The project's description, as Markdown; empty when it has none.</param>
/// <param name="Color">The color its icon is drawn in.</param>
/// <param name="Tags">The project tags, in the order they were created.</param>
/// <param name="Owner">The project's one Owner.</param>
/// <param name="MemberCount">How many members the project has.</param>
/// <param name="TaskCount">The tasks on the board: not archived, not in the trash.</param>
/// <param name="CreatedAt">When the project was created.</param>
/// <param name="CreatedBy">Who created it.</param>
/// <param name="LastChangedAt">When anything in the project last changed (ADR 0042).</param>
/// <param name="Version">Increases with every edit of the name, description or color; sent back with edits (requirements §9.1).</param>
/// <param name="Permissions">The user's permissions in the project, which decide the controls shown.</param>
public sealed record ProjectDetails(
    Guid Id,
    string Key,
    string Name,
    string Description,
    Color Color,
    IReadOnlyList<ProjectTagSummary> Tags,
    UserSummary Owner,
    int MemberCount,
    int TaskCount,
    DateTimeOffset CreatedAt,
    UserSummary CreatedBy,
    DateTimeOffset LastChangedAt,
    int Version,
    IReadOnlyList<PermissionCode> Permissions);
