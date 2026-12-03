// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Ordering;

namespace Flowe.Domain.Columns;

/// <summary>
/// An ordered list of tasks in a project (requirements §8.2). Exactly one column of each project is
/// its done column: created with the project and marked for good, it can't be deleted and stays
/// the last column (architecture: Domain model).
/// </summary>
public sealed class Column : AggregateRoot
{
    /// <summary>For EF Core, which sets the properties itself.</summary>
    private Column()
    {
    }

    public Guid Id { get; private set; }

    public Guid ProjectId { get; private set; }

    public ColumnName Name { get; private set; } = null!;

    /// <summary>The column's place on the board (ADR 0008).</summary>
    public OrderKey OrderKey { get; private set; } = null!;

    /// <summary>Set when the project is created and never changed.</summary>
    public bool IsDone { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>Increases with every change to the name or the settings, for conflict detection (ADR 0007).</summary>
    public int Version { get; private set; }

    /// <summary>Increases with every change, for ordering live updates (ADR 0007).</summary>
    public long Revision { get; private set; }

    /// <summary>
    /// The columns a new project starts with: "To Do", "In Progress" and "Done", which is its done
    /// column (requirements §7.1). Creating the project records the change, so these raise no events.
    /// </summary>
    public static IReadOnlyList<Column> ForNewProject(Guid projectId, Func<Guid> newId, DateTimeOffset now)
    {
        string[] names = ["To Do", "In Progress", "Done"];
        var keys = OrderKey.ManyBetween(null, null, names.Length);
        return
        [
            .. names.Select((name, index) => new Column
            {
                Id = newId(),
                ProjectId = projectId,
                Name = ColumnName.Create(name),
                OrderKey = keys[index],
                IsDone = index == names.Length - 1,
                CreatedAt = now,
                Version = 1,
                Revision = 1,
            }),
        ];
    }
}
