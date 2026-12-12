// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Ordering;

namespace Flowe.Domain.Columns;

/// <summary>
/// An ordered list of tasks in a project (requirements §8.2). Exactly one column of each project is
/// its done column: created with the project and marked for good, it can't be deleted, stays the
/// last column and is always green (architecture: Domain model). Placing columns concerns all of a
/// project's columns, so <see cref="ProjectColumns"/> decides it.
/// </summary>
public sealed class Column : AggregateRoot
{
    /// <summary>Columns per project (architecture: Domain model, Limits).</summary>
    public const int MaxPerProject = 100;

    /// <summary>The done column's color, which never changes (requirements §8.2).</summary>
    public const PaletteColor DoneColor = PaletteColor.Green;

    /// <summary>The color of a column added with "Add column" (requirements §8.2).</summary>
    public const PaletteColor AddedColor = PaletteColor.Slate;

    public static DomainError DoneColumnNotDeletable { get; } =
        new("column.done_column_not_deletable", "The done column can't be deleted.");

    public static DomainError DoneColumnNotMovable { get; } =
        new("column.done_column_not_movable", "The done column always stays last: it can't be moved, and no column can be moved after it.");

    public static DomainError DoneColumnColorFixed { get; } =
        new("column.done_column_color_fixed", "The done column is always green; its color can't be changed.");

    /// <summary>For EF Core, which sets the properties itself.</summary>
    private Column()
    {
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public ColumnName Name { get; private set; } = null!;

    /// <summary>A color of the tag palette, shown as a dot before the name (requirements §8.2).</summary>
    public PaletteColor Color { get; private set; }

    /// <summary>The column's place on the board (ADR 0008).</summary>
    public OrderKey OrderKey { get; private set; } = null!;

    /// <summary>Set when the project is created and never changed.</summary>
    public bool IsDone { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// When the column went to the trash (requirements §8.8). Its tasks keep no mark of their own:
    /// the column's mark takes them off the board, and its restore brings them back (ADR 0009).
    /// </summary>
    public DateTimeOffset? DeletedAt { get; private set; }

    /// <summary>Who moved the column to the trash.</summary>
    public Guid? DeletedBy { get; private set; }

    /// <summary>Whether the column is in the trash.</summary>
    public bool IsInTrash => DeletedAt is not null;

    /// <summary>Increases with every change to the name, the color or the settings, for conflict detection (ADR 0007).</summary>
    public int Version { get; private set; }

    /// <summary>Increases with every change, for ordering live updates (ADR 0007).</summary>
    public long Revision { get; private set; }

    /// <summary>
    /// The columns a new project starts with: "To Do" in blue, "In Progress" in amber and "Done",
    /// which is its done column (requirements §7.1). Creating the project records the change, so
    /// these raise no events.
    /// </summary>
    public static IReadOnlyList<Column> ForNewProject(Guid projectId, Func<Guid> newId, DateTimeOffset now)
    {
        (string Name, PaletteColor Color)[] columns = [("To Do", PaletteColor.Blue), ("In Progress", PaletteColor.Amber), ("Done", DoneColor)];
        var keys = OrderKey.ManyBetween(null, null, columns.Length);
        return
        [
            .. columns.Select((column, index) => new Column
            {
                Id = newId(),
                ProjectId = projectId,
                Name = ColumnName.Create(column.Name),
                Color = column.Color,
                OrderKey = keys[index],
                IsDone = index == columns.Length - 1,
                CreatedAt = now,
                Version = 1,
                Revision = 1,
            }),
        ];
    }

    /// <summary>Changes the name and the color; either may stay as it is.</summary>
    /// <param name="name">The new name, or none to keep it.</param>
    /// <param name="color">The new color, or none to keep it.</param>
    /// <param name="expectedVersion">
    /// The version the change was made on. When it is given and the column has changed since, the
    /// change is refused with <see cref="Versions.Conflict"/> (requirements §9.1).
    /// </param>
    /// <remarks>Names are unique within the project, which <see cref="ProjectColumns.CheckName"/> checks first.</remarks>
    public DomainResult Update(ColumnName? name, PaletteColor? color, int? expectedVersion)
    {
        if (expectedVersion is { } expected && expected != Version)
        {
            return Versions.Conflict;
        }

        var renamed = name is not null && name.Value != Name.Value;
        var recolored = color is { } newColor && newColor != Color;
        if (recolored && IsDone)
        {
            return DoneColumnColorFixed;
        }

        if (!renamed && !recolored)
        {
            return DomainResult.Success;
        }

        if (renamed)
        {
            Raise(new ColumnRenamed(ProjectId, Id, Name.Value, name!.Value));
            Name = name;
        }

        if (recolored)
        {
            Raise(new ColumnRecolored(ProjectId, Id, Name.Value, Color, color!.Value));
            Color = color.Value;
        }

        Version++;
        Revision++;
        return DomainResult.Success;
    }

    /// <summary>
    /// Moves the column with its tasks to the project's trash (requirements §8.2, §8.8). It keeps its
    /// name and its place, which stay reserved for a restore. The done column can't be deleted; a
    /// column already in the trash stays as it was.
    /// </summary>
    /// <param name="userId">Who deletes it.</param>
    /// <param name="now">The time of the deletion, from which the trash counts its 30 days.</param>
    public DomainResult MoveToTrash(Guid userId, DateTimeOffset now)
    {
        if (IsDone)
        {
            return DoneColumnNotDeletable;
        }

        if (IsInTrash)
        {
            return DomainResult.Success;
        }

        DeletedAt = now;
        DeletedBy = userId;
        Revision++;
        Raise(new ColumnDeleted(ProjectId, Id, Name.Value));
        return DomainResult.Success;
    }

    /// <summary>Records that the column is deleted permanently with every task in it; the repository removes the rows (requirements §8.8).</summary>
    public void Purge() => Raise(new ColumnPurged(ProjectId, Id, Name.Value));

    /// <summary>A column added with "Add column", which <see cref="ProjectColumns.Add"/> names and places.</summary>
    internal static Column Added(Guid id, Guid projectId, ColumnName name, OrderKey orderKey, DateTimeOffset now)
    {
        var column = new Column
        {
            Id = id,
            ProjectId = projectId,
            Name = name,
            Color = AddedColor,
            OrderKey = orderKey,
            IsDone = false,
            CreatedAt = now,
            Version = 1,
            Revision = 1,
        };
        column.Raise(new ColumnCreated(projectId, id, name.Value));
        return column;
    }

    /// <summary>
    /// Takes the column out of the trash at its own place, with the tasks deleted together with it
    /// (requirements §8.8), which <see cref="ProjectColumns.Restore"/> does.
    /// </summary>
    internal void Restore()
    {
        DeletedAt = null;
        DeletedBy = null;
        Revision++;
        Raise(new ColumnRestored(ProjectId, Id, Name.Value));
    }

    /// <summary>Moves the column to a new place, which <see cref="ProjectColumns.Move"/> computes.</summary>
    internal void MoveTo(OrderKey orderKey)
    {
        OrderKey = orderKey;
        Revision++;
        Raise(new ColumnMoved(ProjectId, Id, Name.Value));
    }
}
