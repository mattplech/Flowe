// SPDX-License-Identifier: AGPL-3.0-or-later

using System.ComponentModel.DataAnnotations;
using Flowe.Application.Common.Contracts;
using Flowe.Domain.Tags;

namespace Flowe.Application.Projects;

/// <summary>A new project tag, of a new project or added in the project settings (requirements §7.1).</summary>
/// <param name="Name">The name, unique among the project's tags regardless of letter case.</param>
/// <param name="Color">The color of its chip.</param>
/// <remarks>The length attribute only publishes the limit in the OpenAPI document; the validator checks it.</remarks>
public sealed record NewProjectTagInput([property: Length(TagName.MinLength, TagName.MaxLength)] string Name, Color Color);
