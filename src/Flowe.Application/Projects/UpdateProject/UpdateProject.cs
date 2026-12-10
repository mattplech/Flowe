// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.UpdateProject;

/// <summary>
/// Changes a project's name, description or color in its settings (requirements §7.1); the key
/// never changes. With a version, a project changed by someone else since is refused with
/// <c>concurrency.conflict</c>, which carries the project as it is now (requirements §9.1).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="Changes">What changes; a field left out stays as it is.</param>
public sealed record UpdateProject(string ProjectKeyOrId, ProjectChanges Changes) : ICommand<ProjectDetails>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}

/// <summary>A project's new fields; a field left out stays as it is.</summary>
/// <param name="Name">The new name.</param>
/// <param name="Description">The new description, as Markdown; empty clears it.</param>
/// <param name="Color">The new color.</param>
/// <param name="Version">The project's version the edit was made on, for conflict detection (requirements §9.1).</param>
/// <remarks>The length attributes only publish the limits in the OpenAPI document; the validator checks them.</remarks>
public sealed record ProjectChanges(
    [property: Length(ProjectName.MinLength, ProjectName.MaxLength)] string? Name,
    [property: MaxLength(Project.DescriptionMaxLength)] string? Description,
    Color? Color,
    int? Version);
