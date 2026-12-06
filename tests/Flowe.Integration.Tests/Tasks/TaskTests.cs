// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Tasks;

/// <summary>Requirements §8.3, §8.2, §9.1 and §8.11: creating, reading, editing and deleting tasks.</summary>
public sealed class TaskTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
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
    public async Task A_new_task_gets_the_next_task_key_and_the_top_of_its_column()
    {
        var project = await NewProjectAsync("NEW");
        var toDo = await ColumnIdAsync("NEW", "To Do");

        var first = await _browser.CreateTaskAsync("NEW", toDo, "First");
        var second = await _browser.CreateTaskAsync("NEW", toDo, "Second");

        (first.GetProperty("key").GetString(), second.GetProperty("key").GetString()).ShouldBe(("NEW-1", "NEW-2"));
        string.CompareOrdinal(second.GetProperty("orderKey").GetString(), first.GetProperty("orderKey").GetString()).ShouldBeLessThan(0);
        first.GetProperty("priority").GetString().ShouldBe("normal");
        (first.GetProperty("description").GetString(), first.GetProperty("descriptionPreview").GetString()).ShouldBe(("", ""));
        first.GetProperty("completedAt").ValueKind.ShouldBe(JsonValueKind.Null);
        (first.GetProperty("version").GetInt32(), first.GetProperty("revision").GetInt64()).ShouldBe((1, 1L));
        first.GetProperty("createdBy").GetProperty("username").GetString().ShouldBe(FloweApp.SuperAdmin.Username);

        var entry = await app.QueryAsAppAsync(db => db.ActivityLog
            .SingleAsync(entry => entry.ProjectId == project && entry.Action == ActivityActions.TaskCreated && entry.TargetLabel == "NEW-1", Cancellation));
        (entry.TaskId, entry.TargetType).ShouldBe((first.GetProperty("id").GetGuid(), ActivityTargetTypes.Task));
    }

    [Fact]
    public async Task A_task_has_every_field_at_creation_with_its_due_date_read_in_the_users_time_zone()
    {
        await NewProjectAsync("FULL");
        var toDo = await ColumnIdAsync("FULL", "To Do");

        using var response = await _browser.TryCreateTaskAsync("FULL", new
        {
            columnId = toDo,
            title = "  Pricing page copy ",
            description = "## Scope\n\n- **Table**",
            priority = "critical",
            dueAt = "2026-12-24T23:59:00",
        });

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        response.Headers.Location!.ToString().ShouldBe("/api/v1/tasks/FULL-1");
        var task = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        task.GetProperty("title").GetString().ShouldBe("Pricing page copy");
        task.GetProperty("descriptionPreview").GetString().ShouldBe("Scope Table");
        task.GetProperty("priority").GetString().ShouldBe("critical");
        task.GetProperty("dueAt").GetString().ShouldBe("2026-12-24T23:59:00+01:00");
    }

    [Fact]
    public async Task A_task_created_in_the_done_column_is_completed()
    {
        await NewProjectAsync("DONE");

        var task = await _browser.CreateTaskAsync("DONE", await ColumnIdAsync("DONE", "Done"), "Already finished");

        task.GetProperty("completedAt").GetString().ShouldBe(task.GetProperty("createdAt").GetString());
    }

    [Fact]
    public async Task The_board_lists_the_tasks_and_counts_them()
    {
        await NewProjectAsync("BRD");
        var toDo = await ColumnIdAsync("BRD", "To Do");
        var doing = await ColumnIdAsync("BRD", "In Progress");
        await _browser.CreateTaskAsync("BRD", toDo, "One");
        await _browser.CreateTaskAsync("BRD", toDo, "Two");
        await _browser.CreateTaskAsync("BRD", doing, "Three");

        var board = await _browser.ReadBoardAsync("BRD");

        board.GetProperty("project").GetProperty("taskCount").GetInt32().ShouldBe(3);
        board.GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("taskCount").GetInt32()).ShouldBe([2, 1, 0]);
        var tasks = board.GetProperty("tasks").EnumerateArray().ToList();
        tasks.Where(task => task.GetProperty("columnId").GetGuid() == toDo).Select(task => task.GetProperty("title").GetString())
            .ShouldBe(["Two", "One"]);
        var summary = tasks.First();
        summary.TryGetProperty("description", out _).ShouldBeFalse();
        summary.GetProperty("key").GetString().ShouldStartWith("BRD-");
    }

    [Fact]
    public async Task A_task_is_found_by_its_key_in_any_case_and_by_its_ID()
    {
        await NewProjectAsync("FIND");
        var task = await _browser.CreateTaskAsync("FIND", await ColumnIdAsync("FIND", "To Do"), "Findable");

        using var byKey = await _browser.GetTaskAsync("find-1");
        using var byId = await _browser.GetTaskAsync(task.GetProperty("id").GetString()!);

        (await byKey.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("title").GetString().ShouldBe("Findable");
        (await byId.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("key").GetString().ShouldBe("FIND-1");
    }

    [Theory]
    [InlineData("FIND2-99", "task.not_found")]
    [InlineData("NOSUCH-1", "project.not_found")]
    [InlineData("not a key", "project.not_found")]
    [InlineData("0193a0c0-0000-7000-8000-00000000ffff", "project.not_found")]
    public async Task A_task_that_doesnt_exist_is_not_found(string task, string code)
    {
        // Every case runs this; the first one creates the project.
        using var project = await _browser.TryCreateProjectAsync("Project FIND2", "FIND2");

        using var response = await _browser.GetTaskAsync(task);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.ReadErrorCodeAsync()).ShouldBe(code);
    }

    [Fact]
    public async Task A_task_of_a_project_the_user_isnt_a_member_of_looks_like_one_that_doesnt_exist()
    {
        await NewProjectAsync("HIDE");
        var task = await _browser.CreateTaskAsync("HIDE", await ColumnIdAsync("HIDE", "To Do"), "Private");
        using var outsider = app.CreateBrowser();
        await outsider.SignInAsync(await app.CreateUserAsync("tasksoutsider"));

        using var byKey = await outsider.GetTaskAsync("HIDE-1");
        using var byId = await outsider.GetTaskAsync(task.GetProperty("id").GetString()!);
        using var edit = await outsider.UpdateTaskAsync("HIDE-1", new { title = "Mine" });

        foreach (var response in new[] { byKey, byId, edit })
        {
            response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
            (await response.ReadErrorCodeAsync()).ShouldBe("project.not_found");
        }
    }

    [Fact]
    public async Task A_task_cant_be_created_in_a_column_of_another_project()
    {
        await NewProjectAsync("MINE");
        await NewProjectAsync("OTHER");

        using var response = await _browser.TryCreateTaskAsync("MINE", new { columnId = await ColumnIdAsync("OTHER", "To Do"), title = "Smuggled" });

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.ReadErrorCodeAsync()).ShouldBe("column.not_found");
    }

    [Fact]
    public async Task Every_invalid_field_is_reported()
    {
        await NewProjectAsync("BAD");

        using var response = await _browser.TryCreateTaskAsync("BAD", new
        {
            columnId = await ColumnIdAsync("BAD", "To Do"),
            title = "",
            description = new string('x', 50_001),
        });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.ReadProblemAsync()).GetProperty("errors");
        errors.GetProperty("title")[0].GetProperty("code").GetString().ShouldBe("required");
        errors.GetProperty("description")[0].GetProperty("code").GetString().ShouldBe("too_long");
    }

    [Fact]
    public async Task An_edit_changes_the_fields_sent_and_records_them()
    {
        await NewProjectAsync("EDIT");
        var created = await _browser.CreateTaskAsync("EDIT", await ColumnIdAsync("EDIT", "To Do"), "Draft");

        using var response = await _browser.UpdateTaskAsync("EDIT-1", new { title = "Final", priority = "high", dueAt = "2026-12-31T12:00:00+01:00", version = 1 });

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var task = await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        (task.GetProperty("title").GetString(), task.GetProperty("priority").GetString()).ShouldBe(("Final", "high"));
        task.GetProperty("dueAt").GetString().ShouldBe("2026-12-31T12:00:00+01:00");
        (task.GetProperty("version").GetInt32(), task.GetProperty("revision").GetInt64()).ShouldBe((2, 2L));
        task.GetProperty("createdAt").GetString().ShouldBe(created.GetProperty("createdAt").GetString());

        var changes = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.TaskId == task.GetProperty("id").GetGuid() && entry.Action == ActivityActions.TaskUpdated)
            .Select(entry => entry.Changes)
            .SingleAsync(Cancellation));
        changes.ShouldNotBeNull().ShouldContain("\"field\": \"title\"");
    }

    [Fact]
    public async Task A_due_date_is_cleared_with_null_and_kept_when_left_out()
    {
        await NewProjectAsync("DUE");
        using var created = await _browser.TryCreateTaskAsync("DUE", new { columnId = await ColumnIdAsync("DUE", "To Do"), title = "Due", dueAt = "2026-12-24T12:00:00Z" });

        using var kept = await _browser.UpdateTaskAsync("DUE-1", new { title = "Still due" });
        using var cleared = await _browser.UpdateTaskAsync("DUE-1", new { dueAt = (string?)null });

        (await kept.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("dueAt").GetString().ShouldBe("2026-12-24T13:00:00+01:00");
        (await cleared.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("dueAt").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task An_edit_of_a_task_changed_since_is_a_conflict_that_shows_the_task_as_it_is()
    {
        await NewProjectAsync("STALE");
        await _browser.CreateTaskAsync("STALE", await ColumnIdAsync("STALE", "To Do"), "Original");
        using var first = await _browser.UpdateTaskAsync("STALE-1", new { title = "Theirs", version = 1 });

        using var second = await _browser.UpdateTaskAsync("STALE-1", new { title = "Mine", version = 1 });

        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await second.ReadProblemAsync();
        problem.GetProperty("code").GetString().ShouldBe("concurrency.conflict");
        problem.GetProperty("current").GetProperty("title").GetString().ShouldBe("Theirs");
        problem.GetProperty("current").GetProperty("version").GetInt32().ShouldBe(2);
    }

    [Fact]
    public async Task A_deleted_task_is_gone_for_good_and_its_number_isnt_reused()
    {
        var project = await NewProjectAsync("DEL");
        var toDo = await ColumnIdAsync("DEL", "To Do");
        await _browser.CreateTaskAsync("DEL", toDo, "Doomed");

        using var deleted = await _browser.DeleteTaskAsync("DEL-1");
        using var again = await _browser.GetTaskAsync("DEL-1");
        var next = await _browser.CreateTaskAsync("DEL", toDo, "Next");

        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        again.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await again.ReadErrorCodeAsync()).ShouldBe("task.not_found");
        next.GetProperty("key").GetString().ShouldBe("DEL-2");
        (await app.QueryAsAppAsync(db => db.ActivityLog.AnyAsync(entry => entry.ProjectId == project && entry.Action == ActivityActions.TaskDeleted, Cancellation)))
            .ShouldBeTrue();
    }

    [Fact]
    public async Task Deleting_a_column_deletes_its_tasks()
    {
        await NewProjectAsync("COLDEL");
        var doing = await ColumnIdAsync("COLDEL", "In Progress");
        await _browser.CreateTaskAsync("COLDEL", doing, "Inside");

        using var deleted = await _browser.DeleteColumnAsync("COLDEL", doing);
        using var task = await _browser.GetTaskAsync("COLDEL-1");

        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        task.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_Viewer_reads_tasks_but_changes_none_and_a_Member_edits_them()
    {
        var project = await NewProjectAsync("ROLES");
        await _browser.CreateTaskAsync("ROLES", await ColumnIdAsync("ROLES", "To Do"), "Shared");
        var viewer = await app.CreateUserAsync("tasksviewer");
        var member = await app.CreateUserAsync("tasksmember");
        await app.AddMemberAsync(project, viewer, ProjectRole.Viewer.Id);
        await app.AddMemberAsync(project, member, ProjectRole.Member.Id);
        using var asViewer = app.CreateBrowser();
        await asViewer.SignInAsync(viewer);
        using var asMember = app.CreateBrowser();
        await asMember.SignInAsync(member);

        using var read = await asViewer.GetTaskAsync("ROLES-1");
        using var viewerEdit = await asViewer.UpdateTaskAsync("ROLES-1", new { title = "Viewed" });
        using var viewerDelete = await asViewer.DeleteTaskAsync("ROLES-1");
        using var memberEdit = await asMember.UpdateTaskAsync("ROLES-1", new { title = "Edited by a Member" });

        read.StatusCode.ShouldBe(HttpStatusCode.OK);
        viewerEdit.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        viewerDelete.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        memberEdit.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task<Guid> NewProjectAsync(string key) =>
        (await _browser.CreateProjectAsync($"Project {key}", key)).GetProperty("id").GetGuid();

    private async Task<Guid> ColumnIdAsync(string project, string name) =>
        (await _browser.ReadBoardAsync(project)).GetProperty("columns").EnumerateArray()
            .Single(column => column.GetProperty("name").GetString() == name)
            .GetProperty("id").GetGuid();
}
