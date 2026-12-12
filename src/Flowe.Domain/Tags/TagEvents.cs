// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Tags;

/// <summary>A tag was created in the project settings or from a task's tag picker (requirements §8.6, recorded per §10.1).</summary>
public sealed record TagCreated(Guid ProjectId, Guid TagId, string Name) : IDomainEvent;

/// <summary>A tag got a new name.</summary>
public sealed record TagRenamed(Guid ProjectId, Guid TagId, string OldName, string NewName) : IDomainEvent;

/// <summary>A tag got a new color; <paramref name="Name"/> is its name at the time.</summary>
public sealed record TagRecolored(Guid ProjectId, Guid TagId, string Name, PaletteColor OldColor, PaletteColor NewColor) : IDomainEvent;

/// <summary>A tag was moved to the trash, which hides it from every task (requirements §8.6, §8.8).</summary>
public sealed record TagDeleted(Guid ProjectId, Guid TagId, string Name) : IDomainEvent;

/// <summary>A tag came back from the trash, with its places on tasks (requirements §8.6).</summary>
public sealed record TagRestored(Guid ProjectId, Guid TagId, string Name) : IDomainEvent;

/// <summary>
/// A tag was deleted permanently from the trash, together with its places on tasks, by a user or by
/// the 30-day purge (requirements §8.8).
/// </summary>
public sealed record TagPurged(Guid ProjectId, Guid TagId, string Name) : IDomainEvent;
