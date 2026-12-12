// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Tags;

/// <summary>A tag of the project's tasks (requirements §8.6).</summary>
/// <param name="Id">The tag's internal ID.</param>
/// <param name="Name">The tag's name, unique within the project regardless of letter case.</param>
/// <param name="Color">The color of its chip.</param>
/// <param name="Version">Increases with every edit of the name or color; sent back with edits (requirements §9.1).</param>
/// <param name="Revision">Increases with every change.</param>
public sealed record TagSummary(Guid Id, string Name, Color Color, int Version, long Revision);
