// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Projects;

/// <summary>
/// A project as the home page shows it (requirements §13.8). Presence joins it with the step that
/// brings it (architecture: Delivery plan).
/// </summary>
/// <param name="Id">The project's internal ID.</param>
/// <param name="Key">The project key, such as <c>WEB</c>.</param>
/// <param name="Name">The project's name.</param>
/// <param name="Color">The color its icon is drawn in.</param>
/// <param name="Tags">The project tags, in the order they were created.</param>
/// <param name="Owner">The project's one Owner.</param>
/// <param name="TaskCount">The tasks on the board: not archived, not in the trash.</param>
/// <param name="LastChangedAt">When anything in the project last changed (ADR 0042).</param>
/// <param name="Permissions">The user's permissions in the project, which decide the items of its options menu.</param>
/// <param name="Favorite">Whether the user marked the project as one of their favorites.</param>
/// <param name="LastOpenedAt">When the user last opened the project's board, if ever; the most recent make up "Pick up where you left off".</param>
public sealed record ProjectSummary(
    Guid Id,
    string Key,
    string Name,
    Color Color,
    IReadOnlyList<ProjectTagSummary> Tags,
    UserSummary Owner,
    int TaskCount,
    DateTimeOffset LastChangedAt,
    IReadOnlyList<PermissionCode> Permissions,
    bool Favorite,
    DateTimeOffset? LastOpenedAt);
