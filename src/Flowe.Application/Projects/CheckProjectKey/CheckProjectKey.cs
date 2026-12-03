// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.CheckProjectKey;

/// <summary>
/// For the creation dialog, while the user types (requirements §7.1): with a key, whether it is
/// free; with a project name instead, the first free key the name yields. The answer reveals only
/// that some project uses or used a key, so the checks are rate-limited per user.
/// </summary>
/// <remarks>The length attributes only publish the limits in the OpenAPI document; the validator checks them.</remarks>
public sealed record CheckProjectKey(
    [property: Length(ProjectKey.MinLength, ProjectKey.MaxLength)] string? Key,
    [property: Length(ProjectName.MinLength, ProjectName.MaxLength)] string? Name)
    : IQuery<ProjectKeyCheck>, IUserRequest;

/// <param name="Key">The key that was checked, in uppercase, or the key generated from the name.</param>
/// <param name="Available">Whether a new project can have the key; a generated key always can.</param>
public sealed record ProjectKeyCheck(string Key, bool Available);
