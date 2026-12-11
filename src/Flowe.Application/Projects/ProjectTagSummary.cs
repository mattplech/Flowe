// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Projects;

/// <summary>A label on the project itself, shown on its card on the home page (requirements §7.1).</summary>
/// <param name="Id">The project tag's internal ID.</param>
/// <param name="Name">Its name, unique among the project's tags regardless of letter case.</param>
/// <param name="Color">The color of its chip.</param>
/// <param name="Version">Increases with every edit of the name or color; sent back with edits (requirements §9.1).</param>
public sealed record ProjectTagSummary(Guid Id, string Name, Color Color, int Version);
