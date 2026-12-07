// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Ordering;

namespace Flowe.Domain.Tasks;

/// <summary>
/// Where a moved task goes in a column (architecture: Ordering algorithm). Moves name neighbours,
/// never indexes (requirements §8.4), and are resolved in this order: right after
/// <c>after</c> if it is in the column, otherwise right before <c>before</c> if it is, otherwise at
/// the bottom. The neighbours are looked for among every task of the column, those in the trash and
/// the archive included, whose places stay reserved; so a card lands right next to the visible one
/// it was dropped beside.
/// </summary>
public sealed class TaskPlacement
{
    private TaskPlacement(int index, OrderKey? orderKey, IReadOnlyList<PlacedTask>? rebalanced)
    {
        Index = index;
        OrderKey = orderKey;
        Rebalanced = rebalanced;
    }

    /// <summary>The task's index among the column's tasks, the moved task included.</summary>
    public int Index { get; }

    /// <summary>
    /// The task's new key, or none when the move changes nothing, or when the column has to be
    /// rebalanced and the key is in <see cref="Rebalanced"/>.
    /// </summary>
    public OrderKey? OrderKey { get; }

    /// <summary>
    /// When the new key would be longer than <see cref="Ordering.OrderKey.MaxLength"/>: every task of
    /// the column, the moved one included, in their new order with new keys (architecture: Ordering
    /// algorithm). The new keys come after every key the column has now, so they can be written in
    /// any order without two tasks ever sharing a key.
    /// </summary>
    public IReadOnlyList<PlacedTask>? Rebalanced { get; }

    /// <summary>Whether the task is already in this place.</summary>
    public bool IsUnchanged => OrderKey is null && Rebalanced is null;

    /// <summary>The place of a task moved into a column.</summary>
    /// <param name="column">Every task of the target column, in manual order; it may include the moved task.</param>
    /// <param name="movedTaskId">The task that moves.</param>
    /// <param name="after">The task it goes right after.</param>
    /// <param name="before">The task it goes right before.</param>
    public static TaskPlacement Resolve(IReadOnlyList<PlacedTask> column, Guid movedTaskId, Guid? after, Guid? before)
    {
        var current = IndexOf(column, movedTaskId);
        var others = column.Where(task => task.Id != movedTaskId).ToList();
        var afterIndex = after is { } afterId && afterId != movedTaskId ? IndexOf(others, afterId) : -1;
        var beforeIndex = before is { } beforeId && beforeId != movedTaskId ? IndexOf(others, beforeId) : -1;
        var index = afterIndex >= 0 ? afterIndex + 1
            : beforeIndex >= 0 ? beforeIndex
            : others.Count;
        if (index == current)
        {
            return new TaskPlacement(index, null, null);
        }

        var key = Ordering.OrderKey.Between(
            index > 0 ? others[index - 1].OrderKey : null,
            index < others.Count ? others[index].OrderKey : null);
        if (key.Value.Length <= Ordering.OrderKey.MaxLength)
        {
            return new TaskPlacement(index, key, null);
        }

        // Every key is taken from after the column's last one, so no new key equals an old one.
        var last = column.Count > 0 ? column.Max(task => task.OrderKey) : null;
        var keys = Ordering.OrderKey.ManyBetween(last, null, others.Count + 1);
        var ids = others.Select(task => task.Id).ToList();
        ids.Insert(index, movedTaskId);
        return new TaskPlacement(index, null, [.. ids.Select((id, position) => new PlacedTask(id, keys[position]))]);
    }

    private static int IndexOf(IReadOnlyList<PlacedTask> tasks, Guid id)
    {
        for (var index = 0; index < tasks.Count; index++)
        {
            if (tasks[index].Id == id)
            {
                return index;
            }
        }

        return -1;
    }
}

/// <summary>A task's place in its column's manual order.</summary>
public sealed record PlacedTask(Guid Id, OrderKey OrderKey);
