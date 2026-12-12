// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;
using Flowe.Domain.Common;

namespace Flowe.Domain.Tests.Columns;

/// <summary>Requirements §8.2: adding, naming, coloring, moving and deleting columns, with the done column always last.</summary>
public sealed class ProjectColumnsTests
{
    private static readonly Guid ProjectId = Guid.NewGuid();

    [Fact]
    public void New_projects_color_their_columns_blue_amber_and_green() =>
        NewBoard().InOrder.Select(column => column.Color).ShouldBe([PaletteColor.Blue, PaletteColor.Amber, PaletteColor.Green]);

    [Fact]
    public void Add_column_places_a_slate_Column_1_just_before_the_done_column()
    {
        var board = NewBoard();

        var added = board.Add(Guid.NewGuid(), TestData.Now).Value.ShouldNotBeNull();

        Names(board).ShouldBe(["To Do", "In Progress", "Column 1", "Done"]);
        added.Color.ShouldBe(PaletteColor.Slate);
        added.IsDone.ShouldBeFalse();
        KeysAreInOrder(board);
        added.PullEvents().ShouldHaveSingleItem().ShouldBe(new ColumnCreated(ProjectId, added.Id, "Column 1"));
    }

    [Fact]
    public void Placeholder_names_take_the_smallest_free_number_regardless_of_letter_case()
    {
        var board = NewBoard();
        var first = board.Add(Guid.NewGuid(), TestData.Now).Value!;
        board.Add(Guid.NewGuid(), TestData.Now);
        first.Update(ColumnName.Create("Review"), null, null);
        board.InOrder[0].Update(ColumnName.Create("column 3"), null, null);

        board.Add(Guid.NewGuid(), TestData.Now).Value!.Name.Value.ShouldBe("Column 1");
        board.Add(Guid.NewGuid(), TestData.Now).Value!.Name.Value.ShouldBe("Column 4");
    }

    [Fact]
    public void A_project_has_at_most_100_columns()
    {
        var board = NewBoard();
        for (var count = 3; count < Column.MaxPerProject; count++)
        {
            board.Add(Guid.NewGuid(), TestData.Now).Error.ShouldBeNull();
        }

        board.Add(Guid.NewGuid(), TestData.Now).Error.ShouldBe(ProjectColumns.LimitReached);
        board.InOrder.Count.ShouldBe(Column.MaxPerProject);
        board.InOrder[^1].IsDone.ShouldBeTrue();
    }

    [Theory]
    [InlineData("In Progress")]
    [InlineData("in progress")]
    [InlineData("DONE")]
    public void Names_are_unique_regardless_of_letter_case(string name) =>
        NewBoard().CheckName(ColumnName.Create(name), NewBoard().InOrder[0].Id).ShouldBe(ProjectColumns.NameTaken);

    [Fact]
    public void A_column_keeps_its_own_name_in_another_case()
    {
        var board = NewBoard();
        var toDo = board.InOrder[0];

        board.CheckName(ColumnName.Create("TO DO"), toDo.Id).ShouldBeNull();
    }

    [Fact]
    public void Renaming_and_recoloring_record_each_change_and_count_one_version()
    {
        var column = NewBoard().InOrder[0];

        column.Update(ColumnName.Create("Backlog"), PaletteColor.Violet, expectedVersion: 1).IsSuccess.ShouldBeTrue();

        (column.Name.Value, column.Color, column.Version, column.Revision).ShouldBe(("Backlog", PaletteColor.Violet, 2, 2L));
        column.PullEvents().ShouldBe(
        [
            new ColumnRenamed(ProjectId, column.Id, "To Do", "Backlog"),
            new ColumnRecolored(ProjectId, column.Id, "Backlog", PaletteColor.Blue, PaletteColor.Violet),
        ]);
    }

    [Fact]
    public void An_edit_on_an_older_version_is_a_conflict()
    {
        var column = NewBoard().InOrder[0];
        column.Update(ColumnName.Create("Backlog"), null, null);

        column.Update(ColumnName.Create("Ideas"), null, expectedVersion: 1).Error.ShouldBe(Versions.Conflict);
        column.Name.Value.ShouldBe("Backlog");
    }

    [Fact]
    public void An_edit_that_changes_nothing_keeps_the_version()
    {
        var column = NewBoard().InOrder[0];

        column.Update(ColumnName.Create("To Do"), PaletteColor.Blue, expectedVersion: 1).IsSuccess.ShouldBeTrue();

        column.Version.ShouldBe(1);
        column.PullEvents().ShouldBeEmpty();
    }

    [Fact]
    public void The_done_column_is_renamed_but_stays_green()
    {
        var done = NewBoard().InOrder[^1];

        done.Update(ColumnName.Create("Shipped"), null, null).IsSuccess.ShouldBeTrue();
        done.Update(null, PaletteColor.Rose, null).Error.ShouldBe(Column.DoneColumnColorFixed);
        done.Update(null, PaletteColor.Green, null).IsSuccess.ShouldBeTrue();

        (done.Name.Value, done.Color).ShouldBe(("Shipped", PaletteColor.Green));
    }

    [Fact]
    public void A_column_moves_after_another()
    {
        var board = BoardWith("Backlog");
        var backlog = board.Find(Id(board, "Backlog"))!;

        board.Move(backlog, after: null, before: Id(board, "To Do")).IsSuccess.ShouldBeTrue();
        Names(board).ShouldBe(["Backlog", "To Do", "In Progress", "Done"]);

        board.Move(backlog, after: Id(board, "To Do"), before: null).IsSuccess.ShouldBeTrue();
        Names(board).ShouldBe(["To Do", "Backlog", "In Progress", "Done"]);
        KeysAreInOrder(board);
        backlog.PullEvents().OfType<ColumnMoved>().Count().ShouldBe(2);
    }

    [Fact]
    public void Without_a_neighbour_that_is_still_there_a_column_moves_last_before_the_done_column()
    {
        var board = NewBoard();
        var toDo = board.InOrder[0];

        board.Move(toDo, after: Guid.NewGuid(), before: Guid.NewGuid()).IsSuccess.ShouldBeTrue();

        Names(board).ShouldBe(["In Progress", "To Do", "Done"]);
        KeysAreInOrder(board);
    }

    [Fact]
    public void A_move_to_where_the_column_is_changes_nothing()
    {
        var board = NewBoard();
        var inProgress = board.InOrder[1];
        var key = inProgress.OrderKey;

        board.Move(inProgress, after: board.InOrder[0].Id, before: null).IsSuccess.ShouldBeTrue();

        inProgress.OrderKey.ShouldBe(key);
        inProgress.PullEvents().ShouldBeEmpty();
    }

    [Fact]
    public void The_done_column_doesnt_move_and_nothing_moves_after_it()
    {
        var board = NewBoard();
        var done = board.InOrder[^1];

        board.Move(done, after: null, before: board.InOrder[0].Id).Error.ShouldBe(Column.DoneColumnNotMovable);
        board.Move(board.InOrder[0], after: done.Id, before: null).Error.ShouldBe(Column.DoneColumnNotMovable);
        Names(board).ShouldBe(["To Do", "In Progress", "Done"]);
    }

    [Fact]
    public void Only_columns_that_arent_the_done_column_go_to_the_trash()
    {
        var board = NewBoard();
        var toDo = board.InOrder[0];
        var deleter = Guid.NewGuid();

        board.InOrder[^1].MoveToTrash(deleter, TestData.Now).Error.ShouldBe(Column.DoneColumnNotDeletable);
        toDo.MoveToTrash(deleter, TestData.Now).IsSuccess.ShouldBeTrue();

        (toDo.IsInTrash, toDo.DeletedBy).ShouldBe((true, (Guid?)deleter));
        toDo.PullEvents().ShouldHaveSingleItem().ShouldBe(new ColumnDeleted(ProjectId, toDo.Id, "To Do"));
    }

    [Fact]
    public void Columns_in_the_trash_are_off_the_board_but_keep_their_names_places_and_count()
    {
        var columns = Column.ForNewProject(ProjectId, Guid.NewGuid, TestData.Now);
        columns[0].MoveToTrash(Guid.NewGuid(), TestData.Now);
        var board = new ProjectColumns(ProjectId, columns);

        Names(board).ShouldBe(["In Progress", "Done"]);
        board.Find(columns[0].Id).ShouldBeNull();
        board.FindInTrash(columns[0].Id).ShouldBe(columns[0]);
        board.CheckName(ColumnName.Create("to do")).ShouldBe(ProjectColumns.NameInTrash);
        board.CheckName(ColumnName.Create("in progress")).ShouldBe(ProjectColumns.NameTaken);
    }

    [Fact]
    public void Placeholder_names_and_the_limit_count_columns_in_the_trash()
    {
        var board = NewBoard();
        var first = board.Add(Guid.NewGuid(), TestData.Now).Value!;
        first.MoveToTrash(Guid.NewGuid(), TestData.Now);
        board = new ProjectColumns(ProjectId, [.. board.InOrder]);

        board.Add(Guid.NewGuid(), TestData.Now).Value!.Name.Value.ShouldBe("Column 2");
        for (var count = 5; count < Column.MaxPerProject; count++)
        {
            board.Add(Guid.NewGuid(), TestData.Now).Error.ShouldBeNull();
        }

        board.Add(Guid.NewGuid(), TestData.Now).Error.ShouldBe(ProjectColumns.LimitReached);
    }

    [Fact]
    public void Adding_and_moving_columns_leave_the_places_of_columns_in_the_trash_free_for_their_restore()
    {
        var columns = Column.ForNewProject(ProjectId, Guid.NewGuid, TestData.Now);
        var inProgress = columns[1];
        inProgress.MoveToTrash(Guid.NewGuid(), TestData.Now);
        var board = new ProjectColumns(ProjectId, columns);

        board.Add(Guid.NewGuid(), TestData.Now);
        board.Move(columns[0], after: board.InOrder[1].Id, before: null).IsSuccess.ShouldBeTrue();
        board.Restore(inProgress);

        Names(board).ShouldBe(["In Progress", "Column 1", "To Do", "Done"]);
        KeysAreInOrder(board);
        inProgress.PullEvents()[^1].ShouldBe(new ColumnRestored(ProjectId, inProgress.Id, "In Progress"));
    }

    [Fact]
    public void Deleting_a_column_permanently_is_recorded_with_its_name()
    {
        var column = NewBoard().InOrder[0];

        column.Purge();

        column.PullEvents().ShouldHaveSingleItem().ShouldBe(new ColumnPurged(ProjectId, column.Id, "To Do"));
    }

    private static ProjectColumns NewBoard() =>
        new(ProjectId, Column.ForNewProject(ProjectId, Guid.NewGuid, TestData.Now));

    private static ProjectColumns BoardWith(string name)
    {
        var board = NewBoard();
        board.Add(Guid.NewGuid(), TestData.Now).Value!.Update(ColumnName.Create(name), null, null);
        return board;
    }

    private static Guid Id(ProjectColumns board, string name) => board.InOrder.Single(column => column.Name.Value == name).Id;

    private static string[] Names(ProjectColumns board) => [.. board.InOrder.Select(column => column.Name.Value)];

    private static void KeysAreInOrder(ProjectColumns board)
    {
        board.InOrder.Select(column => column.OrderKey).ShouldBeInOrder();
        board.InOrder.Select(column => column.OrderKey).Distinct().Count().ShouldBe(board.InOrder.Count);
    }
}
