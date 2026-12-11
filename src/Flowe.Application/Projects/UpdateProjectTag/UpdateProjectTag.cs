// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Tags;

namespace Flowe.Application.Projects.UpdateProjectTag;

/// <summary>
/// Renames or recolors a project tag (requirements §7.1). With a version, a project tag changed by
/// someone else since is refused with <c>concurrency.conflict</c>, which carries the project tag as
/// it is now (requirements §9.1).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="TagId">The project tag.</param>
/// <param name="Changes">What changes; a field left out stays as it is.</param>
public sealed record UpdateProjectTag(string ProjectKeyOrId, Guid TagId, ProjectTagChanges Changes)
    : ICommand<ProjectTagSummary>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}

/// <summary>A project tag's new name or color; a field left out stays as it is.</summary>
/// <param name="Name">The new name, unique among the project's tags regardless of letter case.</param>
/// <param name="Color">The new color.</param>
/// <param name="Version">The project tag's version the edit was made on, for conflict detection (requirements §9.1).</param>
/// <remarks>The length attribute only publishes the limit in the OpenAPI document; the validator checks it.</remarks>
public sealed record ProjectTagChanges(
    [property: Length(TagName.MinLength, TagName.MaxLength)] string? Name,
    Color? Color,
    int? Version);
