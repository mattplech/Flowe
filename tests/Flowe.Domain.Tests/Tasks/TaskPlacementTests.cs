// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Ordering;
using Flowe.Domain.Tasks;

namespace Flowe.Domain.Tests.Tasks;

/// <summary>Architecture: Ordering algorithm. Moves are resolved after → before → bottom, from neighbours, never indexes.</summary>
public sealed class TaskPlacementTests
{
    private static readonly Guid Moved = Guid.NewGuid();

    [Fact]
    public void A_task_goes_right_after_the_task_named_after()
    {
        var column = Column(3);

        var placement = TaskPlacement.Resolve(column, Moved, column[0].Id, column[2].Id);

        placement.Index.ShouldBe(1);
        Between(placement.OrderKey, column[0], column[1]);
    }

    [Fact]
    public void Without_after_in_the_column_it_goes_right_before_the_task_named_before()
    {
        var column = Column(3);

        var placement = TaskPlacement.Resolve(column, Moved, Guid.NewGuid(), column[2].Id);

        placement.Index.ShouldBe(2);
        Between(placement.OrderKey, column[1], column[2]);
    }

    [Fact]
    public void Without_either_neighbour_it_goes_to_the_bottom()
    {
        var column = Column(2);

        var placement = TaskPlacement.Resolve(column, Moved, null, Guid.NewGuid());

        placement.Index.ShouldBe(2);
        placement.OrderKey!.ShouldBeGreaterThan(column[1].OrderKey);
    }

    [Fact]
    public void Before_the_first_task_it_goes_to_the_top()
    {
        var column = Column(2);

        var placement = TaskPlacement.Resolve(column, Moved, null, column[0].Id);

        placement.Index.ShouldBe(0);
        placement.OrderKey!.ShouldBeLessThan(column[0].OrderKey);
    }

    [Fact]
    public void A_task_dropped_where_it_is_changes_nothing()
    {
        var column = Column(3);
        var moved = column[1].Id;

        TaskPlacement.Resolve(column, moved, column[0].Id, column[2].Id).IsUnchanged.ShouldBeTrue();
        TaskPlacement.Resolve(column, moved, null, column[2].Id).IsUnchanged.ShouldBeTrue();
        TaskPlacement.Resolve(column, column[2].Id, null, null).IsUnchanged.ShouldBeTrue();
    }

    [Fact]
    public void A_task_moved_down_its_own_column_is_counted_without_itself()
    {
        var column = Column(3);

        var placement = TaskPlacement.Resolve(column, column[0].Id, column[2].Id, null);

        placement.Index.ShouldBe(2);
        placement.OrderKey!.ShouldBeGreaterThan(column[2].OrderKey);
    }

    [Fact]
    public void The_task_itself_is_no_neighbour()
    {
        var column = Column(2);

        var placement = TaskPlacement.Resolve(column, column[0].Id, column[0].Id, column[1].Id);

        placement.IsUnchanged.ShouldBeTrue();
    }

    [Fact]
    public void A_key_that_would_grow_too_long_rebalances_the_column_above_every_old_key()
    {
        // Each drop right after the first task halves the same gap, until a key would pass the limit.
        var first = new PlacedTask(Guid.NewGuid(), OrderKey.Between(null, null));
        var next = new PlacedTask(Guid.NewGuid(), OrderKey.Between(first.OrderKey, null));
        var column = new List<PlacedTask> { first, next };
        TaskPlacement placement;
        do
        {
            var id = Guid.NewGuid();
            placement = TaskPlacement.Resolve(column, id, first.Id, null);
            if (placement.OrderKey is { } key)
            {
                column.Insert(1, new PlacedTask(id, key));
            }
        }
        while (placement.Rebalanced is null);

        var rebalanced = placement.Rebalanced;
        rebalanced.Count.ShouldBe(column.Count + 1);
        rebalanced[1].Id.ShouldNotBe(column[1].Id);
        rebalanced.Select(task => task.Id).Where((_, index) => index != 1).ShouldBe(column.Select(task => task.Id));
        rebalanced.ShouldAllBe(task => task.OrderKey.Value.Length <= OrderKey.MaxLength);
        rebalanced.Select(task => task.OrderKey).ShouldBeInOrder(SortDirection.Ascending);
        rebalanced[0].OrderKey.ShouldBeGreaterThan(column.Max(task => task.OrderKey)!);
    }

    private static List<PlacedTask> Column(int count) =>
        [.. OrderKey.ManyBetween(null, null, count).Select(key => new PlacedTask(Guid.NewGuid(), key))];

    private static void Between(OrderKey? key, PlacedTask before, PlacedTask after)
    {
        key.ShouldNotBeNull();
        key.ShouldBeGreaterThan(before.OrderKey);
        key.ShouldBeLessThan(after.OrderKey);
    }
}
