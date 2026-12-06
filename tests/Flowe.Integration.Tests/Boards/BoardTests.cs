// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Text.Json;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Boards;

/// <summary>Requirements §8.1, §7.2 and §11: opening a board, and who may.</summary>
public sealed class BoardTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_board_holds_the_project_its_columns_in_order_and_the_Owners_permissions()
    {
        using var browser = await SignedInAsync(FloweApp.SuperAdmin);
        var project = await browser.CreateProjectAsync("Board Basics", key: "BB", color: "violet");

        var board = await browser.ReadBoardAsync("BB");

        var header = board.GetProperty("project");
        header.GetProperty("id").GetGuid().ShouldBe(project.GetProperty("id").GetGuid());
        (header.GetProperty("key").GetString(), header.GetProperty("name").GetString()).ShouldBe(("BB", "Board Basics"));
        header.GetProperty("color").GetString().ShouldBe("violet");
        header.GetProperty("memberCount").GetInt32().ShouldBe(1);
        header.GetProperty("taskCount").GetInt32().ShouldBe(0);

        var columns = board.GetProperty("columns").EnumerateArray().ToList();
        columns.Select(column => column.GetProperty("name").GetString()).ShouldBe(["To Do", "In Progress", "Done"]);
        columns.Select(column => column.GetProperty("color").GetString()).ShouldBe(["blue", "amber", "green"]);
        columns.Select(column => column.GetProperty("isDone").GetBoolean()).ShouldBe([false, false, true]);
        columns.Select(column => column.GetProperty("orderKey").GetString()).ShouldBeInOrder(SortDirection.Ascending, StringComparer.Ordinal);

        Permissions(board).ShouldBe(
        [
            "view", "createTask", "updateTask", "deleteTask", "manageTags",
            "manageColumns", "manageMembers", "viewActivityLog", "purgeTrash", "manageProject",
        ]);
    }

    [Fact]
    public async Task A_board_opens_by_key_in_any_case_and_by_ID()
    {
        using var browser = await SignedInAsync(FloweApp.SuperAdmin);
        var project = await browser.CreateProjectAsync("Opened Two Ways", key: "OTW");

        (await browser.ReadBoardAsync("otw")).GetProperty("project").GetProperty("key").GetString().ShouldBe("OTW");
        (await browser.ReadBoardAsync(project.GetProperty("id").GetString()!)).GetProperty("project").GetProperty("key").GetString().ShouldBe("OTW");
    }

    [Theory]
    [InlineData("NOPE")]
    [InlineData("not-a-key")]
    [InlineData("0193a0c0-0000-7000-8000-00000000ffff")]
    public async Task A_project_that_doesnt_exist_is_not_found(string project)
    {
        using var browser = await SignedInAsync(FloweApp.SuperAdmin);

        using var response = await browser.GetBoardAsync(project);

        response.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await response.ReadErrorCodeAsync()).ShouldBe("project.not_found");
    }

    [Fact]
    public async Task A_project_the_user_isnt_a_member_of_looks_exactly_like_one_that_doesnt_exist()
    {
        using var owner = await SignedInAsync(FloweApp.SuperAdmin);
        await owner.CreateProjectAsync("Private Plans", key: "PRIV");
        using var outsider = await SignedInAsync(await app.CreateUserAsync("outsider"));

        using var hidden = await outsider.GetBoardAsync("PRIV");
        using var missing = await outsider.GetBoardAsync("NONE");

        hidden.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        var hiddenProblem = await hidden.ReadProblemAsync();
        var missingProblem = await missing.ReadProblemAsync();
        hiddenProblem.GetProperty("code").GetString().ShouldBe(missingProblem.GetProperty("code").GetString());
        hiddenProblem.GetProperty("title").GetString().ShouldBe(missingProblem.GetProperty("title").GetString());
    }

    [Fact]
    public async Task A_Viewer_sees_the_board_with_their_permissions_and_can_change_no_column()
    {
        using var owner = await SignedInAsync(FloweApp.SuperAdmin);
        var project = await owner.CreateProjectAsync("Viewed Project", key: "VIEW");
        var viewer = await app.CreateUserAsync("viewer");
        await app.AddMemberAsync(project.GetProperty("id").GetGuid(), viewer, ProjectRole.Viewer.Id);
        using var browser = await SignedInAsync(viewer);

        var board = await browser.ReadBoardAsync("VIEW");
        using var added = await browser.TryAddColumnAsync("VIEW");

        Permissions(board).ShouldBe(["view"]);
        board.GetProperty("project").GetProperty("memberCount").GetInt32().ShouldBe(2);
        added.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await added.ReadErrorCodeAsync()).ShouldBe("access.forbidden");
    }

    [Fact]
    public async Task A_Member_can_open_the_board_but_not_manage_its_columns()
    {
        using var owner = await SignedInAsync(FloweApp.SuperAdmin);
        var project = await owner.CreateProjectAsync("Member Project", key: "MEMB");
        var member = await app.CreateUserAsync("member");
        await app.AddMemberAsync(project.GetProperty("id").GetGuid(), member, ProjectRole.Member.Id);
        using var browser = await SignedInAsync(member);

        var board = await browser.ReadBoardAsync("MEMB");
        var toDo = board.GetProperty("columns")[0].GetProperty("id").GetGuid();
        using var renamed = await browser.UpdateColumnAsync("MEMB", toDo, new { name = "Mine" });

        Permissions(board).ShouldNotContain("manageColumns");
        renamed.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Boards_need_a_signed_in_user()
    {
        using var browser = app.CreateBrowser();

        using var response = await browser.GetBoardAsync("BB");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static string[] Permissions(JsonElement board) =>
        [.. board.GetProperty("permissions").EnumerateArray().Select(permission => permission.GetString()!)];

    private async Task<Browser> SignedInAsync(TestUser user)
    {
        var browser = app.CreateBrowser();
        await browser.SignInAsync(user);
        return browser;
    }
}
