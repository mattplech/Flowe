// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Domain.Common;
using Flowe.Domain.Ordering;

namespace Flowe.Domain.Columns;

/// <summary>
/// All columns of one project, in board order, for the rules that concern them together: unique
/// names, the column limit, placeholder names and placement, with the done column always last
/// (requirements §8.2). Columns in the trash are part of it: their names stay taken, they count
/// toward the limit, and their places stay reserved for a restore (architecture: Soft delete, trash
/// and archive). The use case loads them under the project's lock, so no other request can add,
/// rename, move or restore a column meanwhile (architecture: Concurrency).
/// </summary>
public sealed class ProjectColumns
{
    private const string PlaceholderName = "Column";

    /// <summary>Every column, those in the trash included, in order of their keys.</summary>
    private readonly List<Column> _all;

    /// <summary>The columns on the board, in board order.</summary>
    private readonly List<Column> _columns;

    /// <param name="projectId">The project.</param>
    /// <param name="columns">All of its columns, those in the trash included.</param>
    public ProjectColumns(Guid projectId, IEnumerable<Column> columns)
    {
        ProjectId = projectId;
        _all = [.. columns.OrderBy(column => column.OrderKey)];
        _columns = [.. _all.Where(column => !column.IsInTrash)];
        if (_all.Any(column => column.ProjectId != projectId))
        {
            throw new ArgumentException("Every column belongs to the project.", nameof(columns));
        }

        if (_all.Count(column => column.IsDone) != 1 || !_all[^1].IsDone || _all[^1].IsInTrash)
        {
            throw new ArgumentException("A project has exactly one done column, which is its last column and never in the trash.", nameof(columns));
        }
    }

    public static DomainError LimitReached { get; } = new(
        "column.limit_reached",
        string.Create(
            CultureInfo.InvariantCulture,
            $"A project can have at most {Column.MaxPerProject} columns, counting those in the trash. Delete one, or empty the trash, to add another."));

    public static DomainError NameTaken { get; } =
        new("column.name_taken", "Another column of this project already has this name.");

    /// <summary>The name belongs to a column in the trash, which the user may restore instead (requirements §8.2).</summary>
    public static DomainError NameInTrash { get; } =
        new("column.name_in_trash", "A column with this name is in the trash. Restore it, or choose another name.");

    public Guid ProjectId { get; }

    /// <summary>The columns on the board, in board order; the done column is the last one.</summary>
    public IReadOnlyList<Column> InOrder => _columns;

    /// <summary>A column on the board.</summary>
    public Column? Find(Guid columnId) => _columns.Find(column => column.Id == columnId);

    /// <summary>A column in the trash.</summary>
    public Column? FindInTrash(Guid columnId) => _all.Find(column => column.Id == columnId && column.IsInTrash);

    /// <summary>The column in the trash with this name, regardless of letter case, which may be restored instead of taking the name (requirements §8.2).</summary>
    public Column? FindInTrash(ColumnName name) => _all.Find(column => column.IsInTrash && SameName(column.Name.Value, name.Value));

    /// <summary>
    /// Whether a column, other than the one renamed, already has this name, regardless of letter
    /// case: <see cref="NameInTrash"/> when that column is in the trash, <see cref="NameTaken"/> otherwise.
    /// </summary>
    public DomainError? CheckName(ColumnName name, Guid? renamedColumnId = null) =>
        _all.Find(column => column.Id != renamedColumnId && SameName(column.Name.Value, name.Value)) switch
        {
            null => null,
            { IsInTrash: true } => NameInTrash,
            _ => NameTaken,
        };

    /// <summary>
    /// "Add column": a column named "Column N", with the smallest N from 1 up that no column uses,
    /// placed last before the done column (requirements §8.2).
    /// </summary>
    public DomainResult<Column> Add(Guid id, DateTimeOffset now)
    {
        if (_all.Count >= Column.MaxPerProject)
        {
            return LimitReached;
        }

        // Between the done column and the key right before it, which may be a column in the trash.
        var done = _all[^1];
        var previous = _all.Count > 1 ? _all[^2].OrderKey : null;
        var column = Column.Added(id, ProjectId, NextPlaceholderName(), OrderKey.Between(previous, done.OrderKey), now);
        _all.Insert(_all.Count - 1, column);
        _columns.Insert(_columns.Count - 1, column);
        return column;
    }

    /// <summary>
    /// Moves a column next to another, resolved like task moves (architecture: Ordering algorithm):
    /// right after <paramref name="after"/> if it is still a column on the board, otherwise right
    /// before <paramref name="before"/>, otherwise last before the done column. The done column
    /// doesn't move, and no column goes after it. A move to where the column already is changes nothing.
    /// </summary>
    public DomainResult Move(Column column, Guid? after, Guid? before)
    {
        if (!_columns.Contains(column))
        {
            throw new ArgumentException("The column is on the project's board.", nameof(column));
        }

        var others = _columns.Where(other => other != column).ToList();
        var afterIndex = after is { } afterId ? others.FindIndex(other => other.Id == afterId) : -1;
        var beforeIndex = before is { } beforeId ? others.FindIndex(other => other.Id == beforeId) : -1;
        if (column.IsDone || (afterIndex >= 0 && others[afterIndex].IsDone))
        {
            return Column.DoneColumnNotMovable;
        }

        // The index in the other columns that the moved column takes; the done column stays after it.
        var target = afterIndex >= 0 ? afterIndex + 1
            : beforeIndex >= 0 ? beforeIndex
            : others.Count - 1;
        if (target == _columns.IndexOf(column))
        {
            return DomainResult.Success;
        }

        // Right after the previous column on the board, before whatever key follows it, which may
        // be a column in the trash: its place stays reserved.
        var allOthers = _all.Where(other => other != column).ToList();
        var previous = target > 0 ? others[target - 1] : null;
        var next = previous is null ? allOthers[0] : allOthers[allOthers.IndexOf(previous) + 1];
        column.MoveTo(OrderKey.Between(previous?.OrderKey, next.OrderKey));
        _columns.Remove(column);
        _columns.Insert(target, column);
        _all.Remove(column);
        _all.Insert(_all.IndexOf(next), column);
        return DomainResult.Success;
    }

    /// <summary>
    /// Takes a column out of the trash at its own place, with the tasks deleted together with it
    /// (requirements §8.8). Its name and place were kept for it, so nothing can be in the way.
    /// </summary>
    public void Restore(Column column)
    {
        if (!_all.Contains(column) || !column.IsInTrash)
        {
            throw new ArgumentException("The column is one of the project's columns in the trash.", nameof(column));
        }

        column.Restore();
        _columns.Clear();
        _columns.AddRange(_all.Where(other => !other.IsInTrash));
    }

    private ColumnName NextPlaceholderName()
    {
        for (var number = 1; ; number++)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"{PlaceholderName} {number}");
            if (!_all.Any(column => SameName(column.Name.Value, name)))
            {
                return ColumnName.Create(name);
            }
        }
    }

    /// <summary>Like the database's unique index on the lower-case name.</summary>
    private static bool SameName(string left, string right) =>
        string.Equals(left.ToLowerInvariant(), right.ToLowerInvariant(), StringComparison.Ordinal);
}
