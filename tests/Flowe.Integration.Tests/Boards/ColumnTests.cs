// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Boards;

/// <summary>Requirements §8.2, §9.1 and §8.11: adding, renaming, recoloring, moving and deleting columns.</summary>
public sealed class ColumnTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    private Browser _browser = null!;

    public async ValueTask InitializeAsync()
    {
        await app.EnsureSetUpAsync();
        _browser = app.CreateBrowser();
        await _browser.SignInAsync(FloweApp.SuperAdmin);
    }

    public ValueTask DisposeAsync()
    {
        _browser.Dispose();
        return ValueTask.CompletedTask;
    }

    [Fact]
    public async Task Add_column_adds_slate_placeholder_columns_just_before_the_done_column()
    {
        var project = await NewProjectAsync("ADD");

        var first = await _browser.AddColumnAsync("ADD");
        var second = await _browser.AddColumnAsync("ADD");

        (first.GetProperty("name").GetString(), first.GetProperty("color").GetString()).ShouldBe(("Column 1", "slate"));
        second.GetProperty("name").GetString().ShouldBe("Column 2");
        (await ColumnNamesAsync("ADD")).ShouldBe(["To Do", "In Progress", "Column 1", "Column 2", "Done"]);

        var entry = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == project && entry.Action == ActivityActions.ColumnCreated)
            .OrderBy(entry => entry.OccurredAt)
            .FirstAsync(Cancellation));
        (entry.TargetId, entry.TargetLabel).ShouldBe((first.GetProperty("id").GetGuid(), "Column 1"));
    }

    [Fact]
    public async Task A_column_is_renamed_and_recolored_in_one_edit()
    {
        await NewProjectAsync("EDIT");
        var toDo = await ColumnIdAsync("EDIT", "To Do");

        using var response = await _browser.UpdateColumnAsync("EDIT", toDo, new { name = "Backlog", color = "violet", version = 1 });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var column = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        (column.GetProperty("name").GetString(), column.GetProperty("color").GetString()).ShouldBe(("Backlog", "violet"));
        column.GetProperty("version").GetInt32().ShouldBe(2);

        var actions = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.TargetId == toDo)
            .Select(entry => entry.Action)
            .ToListAsync(Cancellation));
        actions.ShouldBe([ActivityActions.ColumnRenamed, ActivityActions.ColumnRecolored], ignoreOrder: true);
    }

    [Fact]
    public async Task An_edit_of_a_column_changed_since_is_a_conflict_that_shows_the_column_as_it_is()
    {
        await NewProjectAsync("STALE");
        var toDo = await ColumnIdAsync("STALE", "To Do");
        using var first = await _browser.UpdateColumnAsync("STALE", toDo, new { name = "Ideas", version = 1 });

        using var second = await _browser.UpdateColumnAsync("STALE", toDo, new { name = "Inbox", version = 1 });

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await second.ReadProblemAsync();
        problem.GetProperty("code").GetString().ShouldBe("concurrency.conflict");
        problem.GetProperty("current").GetProperty("name").GetString().ShouldBe("Ideas");
        problem.GetProperty("current").GetProperty("version").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task An_edit_without_a_version_wins()
    {
        await NewProjectAsync("LAST");
        var toDo = await ColumnIdAsync("LAST", "To Do");
        using var first = await _browser.UpdateColumnAsync("LAST", toDo, new { name = "Ideas" });

        using var second = await _browser.UpdateColumnAsync("LAST", toDo, new { name = "Inbox" });

        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ColumnNamesAsync("LAST"))[0].ShouldBe("Inbox");
    }

    [Theory]
    [InlineData("UNIQ", "In Progress")]
    [InlineData("UNIQ2", "DONE")]
    public async Task Names_are_unique_within_the_project_regardless_of_letter_case(string key, string name)
    {
        await NewProjectAsync(key);
        var toDo = await ColumnIdAsync(key, "To Do");

        using var response = await _browser.UpdateColumnAsync(key, toDo, new { name });

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await response.ReadErrorCodeAsync()).ShouldBe("column.name_taken");
    }

    [Fact]
    public async Task Every_invalid_field_is_reported_by_its_name_in_the_body()
    {
        await NewProjectAsync("INVAL");
        var toDo = await ColumnIdAsync("INVAL", "To Do");

        using var response = await _browser.UpdateColumnAsync("INVAL", toDo, new { name = new string('x', 51), version = 0 });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.ReadProblemAsync()).GetProperty("errors");
        errors.GetProperty("name")[0].GetProperty("code").GetString().ShouldBe("too_long");
        errors.GetProperty("version")[0].GetProperty("code").GetString().ShouldBe("out_of_range");
    }

    [Fact]
    public async Task The_done_column_is_renamed_but_stays_green_last_and_on_the_board()
    {
        await NewProjectAsync("DONE");
        var done = await ColumnIdAsync("DONE", "Done");
        var toDo = await ColumnIdAsync("DONE", "To Do");

        using var renamed = await _browser.UpdateColumnAsync("DONE", done, new { name = "Shipped" });
        using var recolored = await _browser.UpdateColumnAsync("DONE", done, new { color = "rose" });
        using var moved = await _browser.MoveColumnAsync("DONE", done, before: toDo);
        using var movedAfter = await _browser.MoveColumnAsync("DONE", toDo, after: done);
        using var deleted = await _browser.DeleteColumnAsync("DONE", done);

        renamed.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await recolored.ReadErrorCodeAsync()).ShouldBe("column.done_column_color_fixed");
        (await moved.ReadErrorCodeAsync()).ShouldBe("column.done_column_not_movable");
        (await movedAfter.ReadErrorCodeAsync()).ShouldBe("column.done_column_not_movable");
        (await deleted.ReadErrorCodeAsync()).ShouldBe("column.done_column_not_deletable");
        (await ColumnNamesAsync("DONE")).ShouldBe(["To Do", "In Progress", "Shipped"]);
    }

    [Fact]
    public async Task Columns_move_after_or_before_another()
    {
        await NewProjectAsync("MOVE");
        var review = (await _browser.AddColumnAsync("MOVE")).GetProperty("id").GetGuid();
        var toDo = await ColumnIdAsync("MOVE", "To Do");

        using var first = await _browser.MoveColumnAsync("MOVE", review, before: toDo);
        (await ColumnNamesAsync("MOVE")).ShouldBe(["Column 1", "To Do", "In Progress", "Done"]);

        using var second = await _browser.MoveColumnAsync("MOVE", review, after: toDo);
        second.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ColumnNamesAsync("MOVE")).ShouldBe(["To Do", "Column 1", "In Progress", "Done"]);
    }

    [Fact]
    public async Task A_neighbour_from_another_project_is_treated_as_gone()
    {
        await NewProjectAsync("MINE");
        await NewProjectAsync("THEIR");
        var foreign = await ColumnIdAsync("THEIR", "To Do");
        var toDo = await ColumnIdAsync("MINE", "To Do");

        using var response = await _browser.MoveColumnAsync("MINE", toDo, before: foreign);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await ColumnNamesAsync("MINE")).ShouldBe(["In Progress", "To Do", "Done"]);
        (await ColumnNamesAsync("THEIR")).ShouldBe(["To Do", "In Progress", "Done"]);
    }

    [Fact]
    public async Task A_column_of_another_project_is_not_found_through_this_one()
    {
        await NewProjectAsync("HERE");
        await NewProjectAsync("THERE");
        var foreign = await ColumnIdAsync("THERE", "To Do");

        using var renamed = await _browser.UpdateColumnAsync("HERE", foreign, new { name = "Taken over" });
        using var moved = await _browser.MoveColumnAsync("HERE", foreign);
        using var deleted = await _browser.DeleteColumnAsync("HERE", foreign);

        foreach (var response in new[] { renamed, moved, deleted })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await response.ReadErrorCodeAsync()).ShouldBe("column.not_found");
        }

        (await ColumnNamesAsync("THERE"))[0].ShouldBe("To Do");
    }

    [Fact]
    public async Task A_deleted_column_is_gone_for_good_and_recorded()
    {
        var project = await NewProjectAsync("DEL");
        var inProgress = await ColumnIdAsync("DEL", "In Progress");

        using var response = await _browser.DeleteColumnAsync("DEL", inProgress);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ColumnNamesAsync("DEL")).ShouldBe(["To Do", "Done"]);
        (await app.QueryAsAppAsync(db => db.Columns.AnyAsync(column => column.Id == inProgress, Cancellation))).ShouldBeFalse();
        (await app.QueryAsAppAsync(db => db.ActivityLog.AnyAsync(
            entry => entry.ProjectId == project && entry.Action == ActivityActions.ColumnDeleted && entry.TargetLabel == "In Progress",
            Cancellation))).ShouldBeTrue();
    }

    [Fact]
    public async Task Column_changes_move_the_projects_last_change_time()
    {
        await NewProjectAsync("TIME");
        var before = (await _browser.ReadBoardAsync("TIME")).GetProperty("project").GetProperty("lastChangedAt").GetDateTimeOffset();

        await _browser.AddColumnAsync("TIME");

        var after = (await _browser.ReadBoardAsync("TIME")).GetProperty("project").GetProperty("lastChangedAt").GetDateTimeOffset();
        after.ShouldBeGreaterThan(before);
    }

    private async Task<Guid> NewProjectAsync(string key) =>
        (await _browser.CreateProjectAsync($"Project {key}", key)).GetProperty("id").GetGuid();

    private async Task<string[]> ColumnNamesAsync(string project) =>
        [.. (await _browser.ReadBoardAsync(project)).GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("name").GetString()!)];

    private async Task<Guid> ColumnIdAsync(string project, string name) =>
        (await _browser.ReadBoardAsync(project)).GetProperty("columns").EnumerateArray()
            .Single(column => column.GetProperty("name").GetString() == name)
            .GetProperty("id").GetGuid();
}
