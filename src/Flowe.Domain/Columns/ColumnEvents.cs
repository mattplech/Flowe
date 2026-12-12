// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Columns;

/// <summary>"Add column" added a column (requirements §8.2, recorded per §10.1).</summary>
public sealed record ColumnCreated(Guid ProjectId, Guid ColumnId, string Name) : IDomainEvent;

/// <summary>A column got a new name.</summary>
public sealed record ColumnRenamed(Guid ProjectId, Guid ColumnId, string OldName, string NewName) : IDomainEvent;

/// <summary>A column got a new color; <paramref name="Name"/> is its name at the time.</summary>
public sealed record ColumnRecolored(Guid ProjectId, Guid ColumnId, string Name, PaletteColor OldColor, PaletteColor NewColor) : IDomainEvent;

/// <summary>A column moved to another place on the board.</summary>
public sealed record ColumnMoved(Guid ProjectId, Guid ColumnId, string Name) : IDomainEvent;

/// <summary>A column was moved to the trash with its tasks (requirements §8.8).</summary>
public sealed record ColumnDeleted(Guid ProjectId, Guid ColumnId, string Name) : IDomainEvent;

/// <summary>A column came back from the trash with the tasks deleted together with it (requirements §8.8).</summary>
public sealed record ColumnRestored(Guid ProjectId, Guid ColumnId, string Name) : IDomainEvent;

/// <summary>
/// A column was deleted permanently from the trash with every task in it, by a user or by the
/// 30-day purge (requirements §8.8).
/// </summary>
public sealed record ColumnPurged(Guid ProjectId, Guid ColumnId, string Name) : IDomainEvent;
