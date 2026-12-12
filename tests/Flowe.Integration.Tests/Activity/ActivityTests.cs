// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Activity;

/// <summary>
/// Requirements §10.1 through the API: the project's activity log, newest first, in pages, with
/// its filters, and a task's history. The clock is moved forward to place entries on other days.
/// </summary>
public sealed class ActivityTests(FakeClockFloweApp app) : IClassFixture<FakeClockFloweApp>, IAsyncLifetime
{
    private static readonly TimeZoneInfo Prague = TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague");

    private static int _sequence;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_log_lists_changes_newest_first_with_who_made_them_and_the_task_as_it_was()
    {
        var (owner, key, _, column) = await ProjectAsync();
        Later();
        var task = await owner.CreateTaskAsync(key, column, "Pricing page");
        var taskKey = task.GetProperty("key").GetString()!;
        Later();
        (await owner.UpdateTaskAsync(taskKey, new { title = "Pricing copy", description = "Long text" })).EnsureSuccessStatusCode();

        var items = (await ReadAsync(await owner.ListActivityAsync(key))).GetProperty("items").EnumerateArray().ToList();

        items.Select(item => item.GetProperty("action").GetString()).ShouldBe(["task.updated", "task.created", "project.created"]);
        var updated = items[0];
        var actor = updated.GetProperty("actor");
        actor.GetProperty("user").GetProperty("displayName").GetString().ShouldBe(FloweApp.SuperAdmin.DisplayName);
        actor.GetProperty("channel").GetString().ShouldBe("browser");
        var entryTask = updated.GetProperty("task");
        entryTask.GetProperty("key").GetString().ShouldBe(taskKey);
        entryTask.GetProperty("title").GetString().ShouldBe("Pricing copy");
        entryTask.GetProperty("exists").GetBoolean().ShouldBeTrue();
        var changes = updated.GetProperty("changes").EnumerateArray().ToList();
        changes.Select(change => change.GetProperty("field").GetString()).ShouldBe(["title", "description"]);
        changes[0].GetProperty("oldValue").GetString().ShouldBe("Pricing page");
        changes[1].GetProperty("valuesOmitted").GetBoolean().ShouldBeTrue();
        var created = items[1];
        created.GetProperty("task").GetProperty("title").GetString().ShouldBe("Pricing page");
        created.GetProperty("changes")[0].GetProperty("newValue").GetString().ShouldBe("To Do");
    }

    [Fact]
    public async Task Pages_follow_one_another_without_gaps_or_repeats()
    {
        var (owner, key, _, column) = await ProjectAsync();
        for (var index = 0; index < 5; index++)
        {
            Later();
            await owner.CreateTaskAsync(key, column, $"Task {index}");
        }

        List<Guid> seen = [];
        string? cursor = null;
        var pages = 0;
        do
        {
            var page = await ReadAsync(await owner.ListActivityAsync(key, $"?limit=2{(cursor is null ? "" : $"&cursor={cursor}")}"));
            seen.AddRange(page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));
            cursor = page.TryGetProperty("nextCursor", out var next) && next.ValueKind == JsonValueKind.String ? next.GetString() : null;
            pages++;
        }
        while (cursor is not null);

        // Five tasks and the project's creation.
        seen.Count.ShouldBe(6);
        seen.Distinct().Count().ShouldBe(6);
        pages.ShouldBe(3);
    }

    [Fact]
    public async Task The_filters_narrow_the_log_by_user_group_and_days_in_the_users_time_zone()
    {
        var (owner, key, projectId, column) = await ProjectAsync();
        var firstDay = Today();
        Later();
        var task = (await owner.CreateTaskAsync(key, column, "Pricing page")).GetProperty("key").GetString()!;
        var memberId = await MemberAsync(projectId, ProjectRole.Member);
        app.FakeClock.Advance(TimeSpan.FromDays(2));
        var thirdDay = Today();
        (await owner.AddAssigneeAsync(task, memberId)).EnsureSuccessStatusCode();
        Later();
        await owner.AddColumnAsync(key);

        (await ActionsAsync(owner, key, "?group=columns")).ShouldBe(["column.created"]);
        (await ActionsAsync(owner, key, "?group=tasks")).ShouldBe(["task.assignee_added", "task.created"]);
        (await ActionsAsync(owner, key, $"?from={Day(thirdDay)}&to={Day(thirdDay)}")).ShouldBe(["column.created", "task.assignee_added"]);
        (await ActionsAsync(owner, key, $"?from={Day(firstDay)}&to={Day(firstDay.AddDays(1))}")).ShouldBe(["task.created", "project.created"]);
        (await ActionsAsync(owner, key, $"?user={memberId}")).ShouldBeEmpty();
        (await ActionsAsync(owner, key, $"?user={await app.UserIdAsync(FloweApp.SuperAdmin.Username)}&group=project")).ShouldBe(["project.created"]);
    }

    [Fact]
    public async Task People_are_shown_with_their_current_names()
    {
        var (owner, key, projectId, column) = await ProjectAsync();
        var task = (await owner.CreateTaskAsync(key, column, "Pricing page")).GetProperty("key").GetString()!;
        var memberId = await MemberAsync(projectId, ProjectRole.Member);
        Later();
        (await owner.AddAssigneeAsync(task, memberId)).EnsureSuccessStatusCode();

        var added = (await ReadAsync(await owner.ListActivityAsync(key, "?group=tasks"))).GetProperty("items")[0];

        added.GetProperty("action").GetString().ShouldBe("task.assignee_added");
        var change = added.GetProperty("changes").EnumerateArray().ShouldHaveSingleItem();
        change.GetProperty("newUser").GetProperty("id").GetGuid().ShouldBe(memberId);
        change.GetProperty("newUser").GetProperty("displayName").GetString().ShouldStartWith("Test act");
    }

    [Fact]
    public async Task A_tasks_history_holds_only_its_own_entries_and_counts_them()
    {
        var (owner, key, _, column) = await ProjectAsync();
        var task = (await owner.CreateTaskAsync(key, column, "Pricing page")).GetProperty("key").GetString()!;
        await owner.CreateTaskAsync(key, column, "Other");
        Later();
        (await owner.UpdateTaskAsync(task, new { priority = "high" })).EnsureSuccessStatusCode();
        Later();
        (await owner.UpdateTaskAsync(task, new { priority = "low" })).EnsureSuccessStatusCode();

        var page = await ReadAsync(await owner.GetTaskHistoryAsync(task, "?limit=2"));

        page.GetProperty("totalCount").GetInt32().ShouldBe(3);
        page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("changes")[0].GetProperty("newValue").GetString())
            .ShouldBe(["low", "high"]);
        var rest = await ReadAsync(await owner.GetTaskHistoryAsync(task, $"?cursor={page.GetProperty("nextCursor").GetString()}"));
        rest.GetProperty("items").EnumerateArray().ShouldHaveSingleItem().GetProperty("action").GetString().ShouldBe("task.created");
        (!rest.TryGetProperty("nextCursor", out var next) || next.ValueKind == JsonValueKind.Null).ShouldBeTrue();
    }

    [Fact]
    public async Task A_task_in_the_trash_keeps_its_entries_but_can_no_longer_be_opened()
    {
        var (owner, key, _, column) = await ProjectAsync();
        Later();
        var task = (await owner.CreateTaskAsync(key, column, "Old blog theme")).GetProperty("key").GetString()!;
        Later();
        (await owner.DeleteTaskAsync(task)).EnsureSuccessStatusCode();

        var items = (await ReadAsync(await owner.ListActivityAsync(key, "?group=tasks"))).GetProperty("items").EnumerateArray().ToList();
        var trash = (await ReadAsync(await owner.ListActivityAsync(key, "?group=trash"))).GetProperty("items").EnumerateArray().ToList();

        items.Select(item => item.GetProperty("action").GetString()).ShouldBe(["task.created"]);
        trash.Select(item => item.GetProperty("action").GetString()).ShouldBe(["task.deleted"]);
        items.Concat(trash).ShouldAllBe(item => !item.GetProperty("task").GetProperty("exists").GetBoolean());
        trash[0].GetProperty("task").GetProperty("title").GetString().ShouldBe("Old blog theme");
        using var history = await owner.GetTaskHistoryAsync(task);
        history.StatusCode.ShouldBe(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Cursors_limits_and_ranges_that_make_no_sense_are_refused()
    {
        var (owner, key, _, _) = await ProjectAsync();

        foreach (var query in new[] { "?cursor=nonsense", "?limit=0", "?limit=201", "?from=2026-12-10&to=2026-12-09", "?group=archive", "?group=1" })
        {
            using var response = await owner.ListActivityAsync(key, query);
            response.StatusCode.ShouldBe(HttpStatusCode.BadRequest, query);
            (await response.ReadErrorCodeAsync()).ShouldBe("validation.failed", query);
        }
    }

    private DateOnly Today() => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(app.FakeClock.GetUtcNow(), Prague).Date);

    /// <summary>The clock stands still otherwise, and entries of the same instant have no order of their own.</summary>
    private void Later() => app.FakeClock.Advance(TimeSpan.FromSeconds(1));

    private static string Day(DateOnly day) => day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    private static async Task<List<string?>> ActionsAsync(Browser browser, string key, string query) =>
        [.. (await ReadAsync(await browser.ListActivityAsync(key, query))).GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("action").GetString())];

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync(Cancellation));
            return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        }
    }

    private async Task<(Browser Owner, string Key, Guid ProjectId, Guid Column)> ProjectAsync()
    {
        var owner = app.CreateBrowser();
        await owner.SignInAsync(FloweApp.SuperAdmin);
        var project = await owner.CreateProjectAsync($"Activity {Interlocked.Increment(ref _sequence)}");
        var key = project.GetProperty("key").GetString()!;
        var column = (await owner.ReadBoardAsync(key)).GetProperty("columns")[0].GetProperty("id").GetGuid();
        return (owner, key, project.GetProperty("id").GetGuid(), column);
    }

    private async Task<Guid> MemberAsync(Guid projectId, ProjectRole role)
    {
        var user = await app.CreateUserAsync($"act{Interlocked.Increment(ref _sequence)}");
        await app.AddMemberAsync(projectId, user, role.Id);
        return await app.UserIdAsync(user.Username);
    }
}
