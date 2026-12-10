// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Projects;

/// <summary>
/// A project as the home page shows it (requirements §13.8). Project tags, favorites and presence
/// join it with the steps that bring them (architecture: Delivery plan).
/// </summary>
/// <param name="Id">The project's internal ID.</param>
/// <param name="Key">The project key, such as <c>WEB</c>.</param>
/// <param name="Name">The project's name.</param>
/// <param name="Color">The color its icon is drawn in.</param>
/// <param name="Owner">The project's one Owner.</param>
/// <param name="TaskCount">The tasks on the board: not archived, not in the trash.</param>
/// <param name="LastChangedAt">When anything in the project last changed (ADR 0042).</param>
/// <param name="Permissions">The user's permissions in the project, which decide the items of its options menu.</param>
public sealed record ProjectSummary(
    Guid Id,
    string Key,
    string Name,
    Color Color,
    UserSummary Owner,
    int TaskCount,
    DateTimeOffset LastChangedAt,
    IReadOnlyList<PermissionCode> Permissions);
