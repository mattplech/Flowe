// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Requests;
using Flowe.Domain.Tags;

namespace Flowe.Application.Tags.UpdateTag;

/// <summary>
/// Renames or recolors a tag (requirements §8.6). With a version, a tag changed by someone else
/// since is refused with <c>concurrency.conflict</c>, which carries the tag as it is now (requirements §9.1).
/// </summary>
/// <param name="ProjectKeyOrId">The project, by key or internal ID.</param>
/// <param name="TagId">The tag, which must belong to the project.</param>
/// <param name="Changes">What changes; a field left out stays as it is.</param>
public sealed record UpdateTag(string ProjectKeyOrId, Guid TagId, TagChanges Changes) : ICommand<TagSummary>, IProjectRequest
{
    public ProjectLocator Project => ProjectLocator.Parse(ProjectKeyOrId);
}

/// <summary>A tag's new name or color; a field left out stays as it is.</summary>
/// <param name="Name">The new name, unique within the project regardless of letter case.</param>
/// <param name="Color">The new color.</param>
/// <param name="Version">The tag's version the edit was made on, for conflict detection (requirements §9.1).</param>
/// <remarks>The length attribute only publishes the limit in the OpenAPI document; the validator checks it.</remarks>
public sealed record TagChanges(
    [property: Length(TagName.MinLength, TagName.MaxLength)] string? Name,
    Color? Color,
    int? Version);
