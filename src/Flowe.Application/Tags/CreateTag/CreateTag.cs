// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Tags;

namespace Flowe.Application.Tags.CreateTag;

/// <summary>
/// Creates a tag for the project's tasks, in the project settings or from a task's tag picker
/// (requirements §8.6). Names are unique within the project regardless of letter case. When a tag
/// in the trash has the name, that tag is restored instead, with its places on tasks, and takes the
/// new spelling and color.
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="Tag">The new tag.</param>
public sealed record CreateTag(string ProjectKeyOrId, NewTag Tag) : ICommand<TagSummary>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}

/// <summary>A new tag's name and color.</summary>
/// <param name="Name">The name, unique within the project regardless of letter case.</param>
/// <param name="Color">The color of its chip.</param>
/// <remarks>The length attribute only publishes the limit in the OpenAPI document; the validator checks it.</remarks>
public sealed record NewTag([property: Length(TagName.MinLength, TagName.MaxLength)] string Name, Color Color);
