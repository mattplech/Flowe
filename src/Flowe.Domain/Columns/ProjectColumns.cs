// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Domain.Common;
using Flowe.Domain.Ordering;

namespace Flowe.Domain.Columns;

/// <summary>
/// All columns of one project, in board order, for the rules that concern them together: unique
/// names, the column limit, placeholder names and placement, with the done column always last
/// (requirements §8.2). The use case loads them under the project's lock, so no other request can
/// add, rename or move a column meanwhile (architecture: Concurrency).
/// </summary>
public sealed class ProjectColumns
{
    private const string PlaceholderName = "Column";

    private readonly List<Column> _columns;

    public ProjectColumns(Guid projectId, IEnumerable<Column> columns)
    {
        ProjectId = projectId;
        _columns = [.. columns.OrderBy(column => column.OrderKey)];
        if (_columns.Any(column => column.ProjectId != projectId))
        {
            throw new ArgumentException("Every column belongs to the project.", nameof(columns));
        }

        if (_columns.Count(column => column.IsDone) != 1 || !_columns[^1].IsDone)
        {
            throw new ArgumentException("A project has exactly one done column, which is its last column.", nameof(columns));
        }
    }

    public static DomainError LimitReached { get; } = new(
        "column.limit_reached",
        string.Create(CultureInfo.InvariantCulture, $"A project can have at most {Column.MaxPerProject} columns. Delete one to add another."));

    public static DomainError NameTaken { get; } =
        new("column.name_taken", "Another column of this project already has this name.");

    public Guid ProjectId { get; }

    /// <summary>The columns in board order; the done column is the last one.</summary>
    public IReadOnlyList<Column> InOrder => _columns;

    public Column? Find(Guid columnId) => _columns.Find(column => column.Id == columnId);

    /// <summary>Whether a column, other than the one renamed, already has this name, regardless of letter case.</summary>
    public DomainError? CheckName(ColumnName name, Guid? renamedColumnId = null) =>
        _columns.Any(column => column.Id != renamedColumnId && SameName(column.Name.Value, name.Value)) ? NameTaken : null;

    /// <summary>
    /// "Add column": a column named "Column N", with the smallest N from 1 up that no column uses,
    /// placed last before the done column (requirements §8.2).
    /// </summary>
    public DomainResult<Column> Add(Guid id, DateTimeOffset now)
    {
        if (_columns.Count >= Column.MaxPerProject)
        {
            return LimitReached;
        }

        var done = _columns[^1];
        var lastOpen = _columns.Count > 1 ? _columns[^2] : null;
        var column = Column.Added(id, ProjectId, NextPlaceholderName(), OrderKey.Between(lastOpen?.OrderKey, done.OrderKey), now);
        _columns.Insert(_columns.Count - 1, column);
        return column;
    }

    /// <summary>
    /// Moves a column next to another, resolved like task moves (architecture: Ordering algorithm):
    /// right after <paramref name="after"/> if it is still a column of the project, otherwise right
    /// before <paramref name="before"/>, otherwise last before the done column. The done column
    /// doesn't move, and no column goes after it. A move to where the column already is changes nothing.
    /// </summary>
    public DomainResult Move(Column column, Guid? after, Guid? before)
    {
        if (!_columns.Contains(column))
        {
            throw new ArgumentException("The column belongs to the project.", nameof(column));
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

        var previous = target > 0 ? others[target - 1].OrderKey : null;
        column.MoveTo(OrderKey.Between(previous, others[target].OrderKey));
        _columns.Remove(column);
        _columns.Insert(target, column);
        return DomainResult.Success;
    }

    private ColumnName NextPlaceholderName()
    {
        for (var number = 1; ; number++)
        {
            var name = string.Create(CultureInfo.InvariantCulture, $"{PlaceholderName} {number}");
            if (!_columns.Any(column => SameName(column.Name.Value, name)))
            {
                return ColumnName.Create(name);
            }
        }
    }

    /// <summary>Like the database's unique index on the lower-case name.</summary>
    private static bool SameName(string left, string right) =>
        string.Equals(left.ToLowerInvariant(), right.ToLowerInvariant(), StringComparison.Ordinal);
}
