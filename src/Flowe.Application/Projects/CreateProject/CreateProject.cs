// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Projects;

namespace Flowe.Application.Projects.CreateProject;

/// <summary>
/// Creates a project, owned by the user, with the columns "To Do", "In Progress" and "Done"
/// (requirements §7.1). Without a key, the first free key the name yields is used, even if another
/// project took the one shown in the meantime; a key the user typed that is no longer free is
/// refused with <c>project.key_unavailable</c>. Project tags given here are saved with the project.
/// </summary>
/// <remarks>The length attributes only publish the limits in the OpenAPI document; the validator checks them.</remarks>
public sealed record CreateProject(
    [property: Length(ProjectName.MinLength, ProjectName.MaxLength)] string Name,
    [property: Length(ProjectKey.MinLength, ProjectKey.MaxLength)] string? Key,
    [property: MaxLength(Project.DescriptionMaxLength)] string? Description,
    Color Color,
    [property: MaxLength(Project.MaxTags)] IReadOnlyList<NewProjectTagInput>? Tags = null)
    : ICommand<ProjectSummary>, IUserRequest;
