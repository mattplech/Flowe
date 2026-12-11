// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Tags;

/// <summary>A tag was created in the project settings or from a task's tag picker (requirements §8.6, recorded per §10.1).</summary>
public sealed record TagCreated(Guid ProjectId, Guid TagId, string Name) : IDomainEvent;

/// <summary>A tag got a new name.</summary>
public sealed record TagRenamed(Guid ProjectId, Guid TagId, string OldName, string NewName) : IDomainEvent;

/// <summary>A tag got a new color; <paramref name="Name"/> is its name at the time.</summary>
public sealed record TagRecolored(Guid ProjectId, Guid TagId, string Name, PaletteColor OldColor, PaletteColor NewColor) : IDomainEvent;

/// <summary>
/// A tag was deleted for good, together with its place on every task, which the trash will turn
/// into moving it there (requirements §8.11).
/// </summary>
public sealed record TagDeleted(Guid ProjectId, Guid TagId, string Name) : IDomainEvent;
