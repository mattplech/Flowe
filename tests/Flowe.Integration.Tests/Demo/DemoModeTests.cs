// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Demo;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Demo;

/// <summary>Requirements §4.6: demo mode starts set up, with the sample data entered by the demo users.</summary>
public sealed class DemoModeTests(DemoFloweApp app) : IClassFixture<DemoFloweApp>
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_status_says_demo_mode_is_on_and_setup_is_done_without_naming_any_account()
    {
        using var browser = app.CreateLocalBrowser();

        using var response = await browser.Http.GetAsync(new Uri("/api/v1/system/status", UriKind.Relative), Cancellation);
        var body = await response.Content.ReadAsStringAsync(Cancellation);

        var status = JsonDocument.Parse(body).RootElement;
        status.GetProperty("demo").GetBoolean().ShouldBeTrue();
        status.GetProperty("setupRequired").GetBoolean().ShouldBeFalse();
        body.ShouldNotContain(DemoAccounts.Password);
        body.ShouldNotContain(DemoAccounts.John.Username);
    }

    [Theory]
    [MemberData(nameof(Accounts))]
    public async Task Every_demo_account_signs_in_with_the_published_password(string username)
    {
        using var browser = app.CreateLocalBrowser();

        using var response = await browser.TrySignInAsync(username, DemoAccounts.Password);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task The_Super_Admin_has_projects_in_several_roles_and_a_pending_invitation()
    {
        using var browser = await SignedInAsync(DemoAccounts.John);

        var projects = await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects", Cancellation);
        var invitations = await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/me/invitations", Cancellation);

        projects.EnumerateArray().Select(project => project.GetProperty("key").GetString())
            .ShouldBe(["WEB", "APP", "LAUNCH"], ignoreOrder: true);
        invitations.EnumerateArray().Select(invitation => invitation.GetProperty("project").GetProperty("key").GetString())
            .ShouldBe(["OFFICE"]);
    }

    [Fact]
    public async Task The_Super_Admin_has_favorites_recently_opened_projects_and_a_sorted_column()
    {
        using var browser = await SignedInAsync(DemoAccounts.John);

        var projects = (await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects", Cancellation)).EnumerateArray().ToList();
        var board = await browser.ReadBoardAsync("WEB");

        projects.Where(project => project.GetProperty("favorite").GetBoolean())
            .Select(project => project.GetProperty("key").GetString())
            .ShouldBe(["WEB", "LAUNCH"], ignoreOrder: true);
        projects.OrderByDescending(project => project.GetProperty("lastOpenedAt").GetDateTimeOffset())
            .Select(project => project.GetProperty("key").GetString())
            .ShouldBe(["WEB", "APP", "LAUNCH"]);
        var inProgress = board.GetProperty("columns").EnumerateArray()
            .Single(column => column.GetProperty("name").GetString() == "In Progress").GetProperty("id").GetGuid();
        board.GetProperty("sortModes").GetProperty(inProgress.ToString()).GetString().ShouldBe("dueDate");
    }

    [Fact]
    public async Task A_board_has_its_columns_and_tasks_in_order_with_completed_tasks_in_the_done_column()
    {
        using var browser = await SignedInAsync(DemoAccounts.John);

        var board = await browser.ReadBoardAsync("WEB");

        var columns = board.GetProperty("columns").EnumerateArray().ToList();
        columns.Select(column => column.GetProperty("name").GetString()).ShouldBe(["To Do", "In Progress", "Review", "Done"]);
        var tasks = board.GetProperty("tasks").EnumerateArray().ToList();
        tasks.Count.ShouldBe(12);
        var toDo = columns[0].GetProperty("id").GetGuid();
        tasks.First(task => task.GetProperty("columnId").GetGuid() == toDo)
            .GetProperty("title").GetString().ShouldBe("Write the copy for the pricing page");
        var doneColumn = columns[^1].GetProperty("id").GetGuid();
        tasks.Where(task => task.GetProperty("columnId").GetGuid() == doneColumn)
            .ShouldAllBe(task => task.GetProperty("completedAt").ValueKind == JsonValueKind.String);
        board.GetProperty("members").GetArrayLength().ShouldBe(5);
    }

    [Fact]
    public async Task Projects_have_project_tags_and_tasks_have_tags()
    {
        using var browser = await SignedInAsync(DemoAccounts.John);

        var projects = (await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects", Cancellation)).EnumerateArray().ToList();
        var board = await browser.ReadBoardAsync("WEB");

        projects.Single(project => project.GetProperty("key").GetString() == "WEB").GetProperty("tags").EnumerateArray()
            .Select(tag => tag.GetProperty("name").GetString()).ShouldBe(["Design", "Q1"]);
        board.GetProperty("tags").GetArrayLength().ShouldBe(5);
        var header = board.GetProperty("tasks").EnumerateArray()
            .Single(task => task.GetProperty("title").GetString() == "Build the new navigation header");
        header.GetProperty("tags").GetArrayLength().ShouldBe(2);
    }

    [Fact]
    public async Task The_trash_holds_what_the_demo_users_deleted_as_each_may_see_it()
    {
        using var john = await SignedInAsync(DemoAccounts.John);
        using var priya = await SignedInAsync(DemoAccounts.Priya);

        var owners = await john.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects/WEB/trash", Cancellation);
        var members = await priya.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects/WEB/trash", Cancellation);

        owners.GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("name").GetString())
            .ShouldBe(["To Do", "In Progress", "Design review", "Done"]);
        var designReview = owners.GetProperty("columns")[2].GetProperty("tasks").EnumerateArray().ToList();
        designReview.Count.ShouldBe(3);
        designReview.Count(task => !task.GetProperty("deletedWithColumn").GetBoolean()).ShouldBe(1);
        owners.GetProperty("tags").EnumerateArray().Select(tag => tag.GetProperty("name").GetString()).ShouldBe(["Legacy", "Experiments"]);
        members.GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("name").GetString())
            .ShouldBe(["To Do", "In Progress", "Done"]);

        // The other projects have trash too: a task and a tag, and a column with its tasks.
        var app = await john.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects/APP/trash", Cancellation);
        app.GetProperty("columns").GetArrayLength().ShouldBe(1);
        app.GetProperty("tags").EnumerateArray().Select(tag => tag.GetProperty("name").GetString()).ShouldBe(["Beta"]);
        var launch = await priya.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects/LAUNCH/trash", Cancellation);
        launch.GetProperty("columns").EnumerateArray().Single().GetProperty("tasks").GetArrayLength().ShouldBe(2);
    }

    [Fact]
    public async Task The_sample_data_is_the_demo_users_own_work_in_the_activity_log()
    {
        var actors = await app.QueryAsAppAsync(db => db.Database
            .SqlQuery<string>($"""
                SELECT DISTINCT users.username AS "Value" FROM activity_log
                JOIN users ON users.id = activity_log.actor_user_id
                WHERE activity_log.actor_channel = 'browser'
                """)
            .ToListAsync(Cancellation));

        actors.ShouldBe(DemoAccounts.All.Select(account => account.Username), ignoreOrder: true);
    }

    public static TheoryData<string> Accounts { get; } = [.. DemoAccounts.All.Select(account => account.Username)];

    private async Task<Browser> SignedInAsync(DemoAccount account)
    {
        var browser = app.CreateLocalBrowser();
        await browser.SignInAsync(new TestUser(account.Username, account.DisplayName, DemoAccounts.Password));
        return browser;
    }
}
