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

/// <summary>A column was deleted for good, which the trash will turn into moving it there (requirements §8.11).</summary>
public sealed record ColumnDeleted(Guid ProjectId, Guid ColumnId, string Name) : IDomainEvent;
