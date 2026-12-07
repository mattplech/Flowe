// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Tasks;

/// <summary>Requirements §8.4, §8.2 and §9.1, architecture: Ordering algorithm and Concurrency: moving tasks.</summary>
public sealed class TaskMoveTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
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
    public async Task A_task_moves_after_a_task_of_another_column_and_the_move_is_recorded()
    {
        var project = await NewProjectAsync("MOV");
        var toDo = await ColumnIdAsync("MOV", "To Do");
        var doing = await ColumnIdAsync("MOV", "In Progress");
        var moved = await CreateAsync("MOV", toDo, "Moved");
        var lower = await CreateAsync("MOV", doing, "Lower");
        var upper = await CreateAsync("MOV", doing, "Upper");

        using var response = await _browser.MoveTaskAsync("MOV-1", doing, after: upper, before: lower);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var task = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        (task.GetProperty("columnId").GetGuid(), task.GetProperty("revision").GetInt64()).ShouldBe((doing, 2L));
        task.TryGetProperty("description", out _).ShouldBeFalse();
        (await TitlesAsync("MOV", doing)).ShouldBe(["Upper", "Moved", "Lower"]);
        (await TitlesAsync("MOV", toDo)).ShouldBeEmpty();

        var entry = await app.QueryAsAppAsync(db => db.ActivityLog
            .SingleAsync(entry => entry.ProjectId == project && entry.Action == ActivityActions.TaskMoved, Cancellation));
        (entry.TaskId, entry.TargetLabel).ShouldBe((moved, "MOV-1"));
        entry.Changes.ShouldNotBeNull().ShouldContain("\"newValue\": \"In Progress\"");
    }

    [Fact]
    public async Task Moves_within_a_column_reorder_it_without_changing_the_update_time()
    {
        await NewProjectAsync("ORD");
        var toDo = await ColumnIdAsync("ORD", "To Do");
        await CreateAsync("ORD", toDo, "Third");
        await CreateAsync("ORD", toDo, "Second");
        var first = await CreateAsync("ORD", toDo, "First");
        var before = await TaskAsync("ORD-3");

        using var toBottom = await _browser.MoveTaskAsync("ORD-3", toDo);
        (await TitlesAsync("ORD", toDo)).ShouldBe(["Second", "Third", "First"]);
        using var toTop = await _browser.MoveTaskAsync("ORD-3", toDo, before: await IdAsync("ORD-2"));
        (await TitlesAsync("ORD", toDo)).ShouldBe(["First", "Second", "Third"]);

        var after = await TaskAsync("ORD-3");
        after.GetProperty("id").GetGuid().ShouldBe(first);
        after.GetProperty("updatedAt").GetString().ShouldBe(before.GetProperty("updatedAt").GetString());
        (after.GetProperty("version").GetInt32(), after.GetProperty("revision").GetInt64()).ShouldBe((1, 3L));
    }

    [Fact]
    public async Task A_move_to_where_the_task_is_changes_nothing()
    {
        var project = await NewProjectAsync("SAME");
        var toDo = await ColumnIdAsync("SAME", "To Do");
        var lower = await CreateAsync("SAME", toDo, "Lower");
        await CreateAsync("SAME", toDo, "Upper");

        using var response = await _browser.MoveTaskAsync("SAME-2", toDo, before: lower);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("revision").GetInt64().ShouldBe(1L);
        (await app.QueryAsAppAsync(db => db.ActivityLog.AnyAsync(
            entry => entry.ProjectId == project && entry.Action == ActivityActions.TaskMoved, Cancellation))).ShouldBeFalse();
    }

    [Fact]
    public async Task Neighbours_that_left_the_column_send_the_task_to_the_bottom()
    {
        await NewProjectAsync("GONE");
        var toDo = await ColumnIdAsync("GONE", "To Do");
        var doing = await ColumnIdAsync("GONE", "In Progress");
        await CreateAsync("GONE", doing, "Bottom");
        await CreateAsync("GONE", doing, "Top");
        var elsewhere = await CreateAsync("GONE", toDo, "Elsewhere");
        await CreateAsync("GONE", toDo, "Moved");

        using var response = await _browser.MoveTaskAsync("GONE-4", doing, after: elsewhere, before: Guid.NewGuid());

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await TitlesAsync("GONE", doing)).ShouldBe(["Top", "Bottom", "Moved"]);
    }

    [Fact]
    public async Task Entering_the_done_column_completes_a_task_and_leaving_it_clears_the_time()
    {
        await NewProjectAsync("FIN");
        var toDo = await ColumnIdAsync("FIN", "To Do");
        var done = await ColumnIdAsync("FIN", "Done");
        await CreateAsync("FIN", toDo, "Finish me");

        using var finished = await _browser.MoveTaskAsync("FIN-1", done);
        var completed = await finished.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        using var reopened = await _browser.MoveTaskAsync("FIN-1", toDo);
        var open = await reopened.Content.ReadFromJsonAsync<JsonElement>(Cancellation);

        completed.GetProperty("completedAt").GetString().ShouldBe(completed.GetProperty("updatedAt").GetString());
        open.GetProperty("completedAt").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task A_task_cant_move_to_a_column_of_another_project_or_one_that_doesnt_exist()
    {
        await NewProjectAsync("KEEP");
        await NewProjectAsync("AWAY");
        await CreateAsync("KEEP", await ColumnIdAsync("KEEP", "To Do"), "Stays");

        using var foreign = await _browser.MoveTaskAsync("KEEP-1", await ColumnIdAsync("AWAY", "To Do"));
        using var missing = await _browser.MoveTaskAsync("KEEP-1", Guid.NewGuid());
        using var noTask = await _browser.MoveTaskAsync("KEEP-9", await ColumnIdAsync("KEEP", "Done"));

        foreach (var response in new[] { foreign, missing })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await response.ReadErrorCodeAsync()).ShouldBe("column.not_found");
        }

        (await noTask.ReadErrorCodeAsync()).ShouldBe("task.not_found");
        (await TitlesAsync("AWAY", await ColumnIdAsync("AWAY", "To Do"))).ShouldBeEmpty();
    }

    [Fact]
    public async Task A_move_doesnt_change_the_version_so_an_edit_made_before_it_still_saves()
    {
        await NewProjectAsync("EDMV");
        await CreateAsync("EDMV", await ColumnIdAsync("EDMV", "To Do"), "Draft");
        using var moved = await _browser.MoveTaskAsync("EDMV-1", await ColumnIdAsync("EDMV", "In Progress"));

        using var edited = await _browser.UpdateTaskAsync("EDMV-1", new { title = "Final", version = 1 });

        edited.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Moves_into_one_column_at_once_all_land_with_keys_of_their_own()
    {
        await NewProjectAsync("RUSH");
        var toDo = await ColumnIdAsync("RUSH", "To Do");
        var doing = await ColumnIdAsync("RUSH", "In Progress");
        for (var i = 0; i < 8; i++)
        {
            await CreateAsync("RUSH", toDo, $"Task {i}");
        }

        var responses = await Task.WhenAll(Enumerable.Range(1, 8).Select(number => _browser.MoveTaskAsync($"RUSH-{number}", doing)));

        responses.ShouldAllBe(response => response.StatusCode == HttpStatusCode.OK);
        foreach (var response in responses)
        {
            response.Dispose();
        }

        (await TitlesAsync("RUSH", doing)).Count.ShouldBe(8);
    }

    [Fact]
    public async Task A_column_whose_keys_grow_too_long_is_rebalanced()
    {
        await NewProjectAsync("BAL");
        var doing = await ColumnIdAsync("BAL", "In Progress");
        var lower = await CreateAsync("BAL", doing, "Lower");
        var upper = await CreateAsync("BAL", doing, "Upper");
        await CreateAsync("BAL", await ColumnIdAsync("BAL", "To Do"), "Moved");

        // Many drops into the same gap leave neighbours like these, whose midpoint is 65 characters long.
        var upperKey = "a0" + new string('1', 62);
        var lowerKey = upperKey + "2";
        await app.ExecuteAsAppAsync($"UPDATE tasks SET order_key = {upperKey} WHERE id = {upper}");
        await app.ExecuteAsAppAsync($"UPDATE tasks SET order_key = {lowerKey} WHERE id = {lower}");

        using var response = await _browser.MoveTaskAsync("BAL-3", doing, after: upper);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var tasks = await TasksAsync("BAL", doing);
        tasks.Select(task => task.GetProperty("title").GetString()).ShouldBe(["Upper", "Moved", "Lower"]);
        tasks.ShouldAllBe(task => task.GetProperty("orderKey").GetString()!.Length <= 64);
        tasks.Select(task => task.GetProperty("revision").GetInt64()).ShouldBe([2L, 2L, 2L]);
    }

    [Fact]
    public async Task A_Viewer_cant_move_tasks_and_a_Member_can()
    {
        var project = await NewProjectAsync("MROLE");
        var doing = await ColumnIdAsync("MROLE", "In Progress");
        await CreateAsync("MROLE", await ColumnIdAsync("MROLE", "To Do"), "Shared");
        var viewer = await app.CreateUserAsync("moveviewer");
        var member = await app.CreateUserAsync("movemember");
        await app.AddMemberAsync(project, viewer, ProjectRole.Viewer.Id);
        await app.AddMemberAsync(project, member, ProjectRole.Member.Id);
        using var asViewer = app.CreateBrowser();
        await asViewer.SignInAsync(viewer);
        using var asMember = app.CreateBrowser();
        await asMember.SignInAsync(member);

        using var byViewer = await asViewer.MoveTaskAsync("MROLE-1", doing);
        using var byMember = await asMember.MoveTaskAsync("MROLE-1", doing);

        byViewer.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        byMember.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task<Guid> NewProjectAsync(string key) =>
        (await _browser.CreateProjectAsync($"Project {key}", key)).GetProperty("id").GetGuid();

    private async Task<Guid> CreateAsync(string project, Guid columnId, string title) =>
        (await _browser.CreateTaskAsync(project, columnId, title)).GetProperty("id").GetGuid();

    private async Task<JsonElement> TaskAsync(string key)
    {
        using var response = await _browser.GetTaskAsync(key);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
    }

    private async Task<Guid> IdAsync(string key) => (await TaskAsync(key)).GetProperty("id").GetGuid();

    private async Task<Guid> ColumnIdAsync(string project, string name) =>
        (await _browser.ReadBoardAsync(project)).GetProperty("columns").EnumerateArray()
            .Single(column => column.GetProperty("name").GetString() == name)
            .GetProperty("id").GetGuid();

    /// <summary>A column's tasks as the board lists them, in manual order.</summary>
    private async Task<List<JsonElement>> TasksAsync(string project, Guid columnId) =>
        [.. (await _browser.ReadBoardAsync(project)).GetProperty("tasks").EnumerateArray()
            .Where(task => task.GetProperty("columnId").GetGuid() == columnId)];

    private async Task<List<string?>> TitlesAsync(string project, Guid columnId) =>
        [.. (await TasksAsync(project, columnId)).Select(task => task.GetProperty("title").GetString())];
}
