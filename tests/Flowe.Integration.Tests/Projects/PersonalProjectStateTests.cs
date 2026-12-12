// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Projects;

/// <summary>
/// Requirements §8.4 and §13.8: each member's own favorites, recently opened projects and column
/// sort modes, which change nothing for anyone else and aren't changes in the project.
/// </summary>
public sealed class PersonalProjectStateTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static int _sequence;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_star_marks_the_project_as_a_favorite_of_that_member_only()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (member, _) = await MemberAsync(projectId);

        (await owner.AddFavoriteAsync(key)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await owner.AddFavoriteAsync(key)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await SummaryAsync(owner, key)).GetProperty("favorite").GetBoolean().ShouldBeTrue();
        (await owner.ReadBoardAsync(key)).GetProperty("project").GetProperty("favorite").GetBoolean().ShouldBeTrue();
        (await SummaryAsync(member, key)).GetProperty("favorite").GetBoolean().ShouldBeFalse();
        (await member.ReadBoardAsync(key)).GetProperty("project").GetProperty("favorite").GetBoolean().ShouldBeFalse();

        (await owner.RemoveFavoriteAsync(key)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await SummaryAsync(owner, key)).GetProperty("favorite").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Leaving_a_project_removes_it_from_the_favorites()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (member, memberId) = await MemberAsync(projectId);
        (await member.AddFavoriteAsync(key)).EnsureSuccessStatusCode();
        (await member.RecordProjectOpenedAsync(key)).EnsureSuccessStatusCode();

        (await member.LeaveProjectAsync(key)).EnsureSuccessStatusCode();

        (await StateCountAsync(projectId, memberId)).ShouldBe(0);
        await JoinAsync(projectId, memberId);
        var summary = await SummaryAsync(member, key);
        summary.GetProperty("favorite").GetBoolean().ShouldBeFalse();
        summary.GetProperty("lastOpenedAt").ValueKind.ShouldBe(JsonValueKind.Null);
        (await owner.RemoveMemberAsync(key, memberId)).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task A_removed_member_loses_their_favorite_too()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (member, memberId) = await MemberAsync(projectId);
        (await member.AddFavoriteAsync(key)).EnsureSuccessStatusCode();

        (await owner.RemoveMemberAsync(key, memberId)).EnsureSuccessStatusCode();

        (await StateCountAsync(projectId, memberId)).ShouldBe(0);
    }

    [Fact]
    public async Task Opening_a_board_is_recorded_for_the_user_without_changing_the_project()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (member, _) = await MemberAsync(projectId);
        var before = (await SummaryAsync(owner, key)).GetProperty("lastChangedAt").GetDateTimeOffset();
        (await SummaryAsync(owner, key)).GetProperty("lastOpenedAt").ValueKind.ShouldBe(JsonValueKind.Null);

        (await owner.RecordProjectOpenedAsync(key)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var first = (await SummaryAsync(owner, key)).GetProperty("lastOpenedAt").GetDateTimeOffset();
        (await owner.RecordProjectOpenedAsync(key)).EnsureSuccessStatusCode();
        var second = (await SummaryAsync(owner, key)).GetProperty("lastOpenedAt").GetDateTimeOffset();

        second.ShouldBeGreaterThanOrEqualTo(first);
        (await SummaryAsync(owner, key)).GetProperty("lastChangedAt").GetDateTimeOffset().ShouldBe(before);
        (await SummaryAsync(member, key)).GetProperty("lastOpenedAt").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task A_sort_mode_is_kept_per_user_and_column_and_manual_is_the_default()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (viewer, _) = await MemberAsync(projectId, "Viewer");
        var columns = await ColumnIdsAsync(owner, key);

        (await viewer.SetSortModeAsync(key, columns[0], "dueDate")).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await viewer.SetSortModeAsync(key, columns[1], "titleDescending")).EnsureSuccessStatusCode();
        (await viewer.SetSortModeAsync(key, columns[1], "priority")).EnsureSuccessStatusCode();

        var sortModes = (await viewer.ReadBoardAsync(key)).GetProperty("sortModes");
        sortModes.GetProperty(columns[0].ToString()).GetString().ShouldBe("dueDate");
        sortModes.GetProperty(columns[1].ToString()).GetString().ShouldBe("priority");
        (await owner.ReadBoardAsync(key)).GetProperty("sortModes").EnumerateObject().ShouldBeEmpty();

        (await viewer.SetSortModeAsync(key, columns[0], "manual")).EnsureSuccessStatusCode();
        (await viewer.ReadBoardAsync(key)).GetProperty("sortModes").EnumerateObject().Select(column => column.Name)
            .ShouldBe([columns[1].ToString()]);
    }

    [Fact]
    public async Task A_column_of_another_project_is_not_found_and_an_unknown_mode_is_refused()
    {
        var (owner, key, _) = await ProjectAsync();
        var (other, otherKey, _) = await ProjectAsync();
        var foreignColumn = (await ColumnIdsAsync(other, otherKey))[0];

        using var foreign = await owner.SetSortModeAsync(key, foreignColumn, "dueDate");
        foreign.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await foreign.ReadErrorCodeAsync()).ShouldBe("column.not_found");

        using var unknown = await owner.SetSortModeAsync(key, (await ColumnIdsAsync(owner, key))[0], "byColor");
        unknown.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_column_keeps_its_sort_modes_in_the_trash_and_loses_them_when_deleted_permanently()
    {
        var (owner, key, _) = await ProjectAsync();
        var column = (await owner.AddColumnAsync(key)).GetProperty("id").GetGuid();
        (await owner.SetSortModeAsync(key, column, "newestFirst")).EnsureSuccessStatusCode();
        var count = () => app.QueryAsAppAsync(db => db.Database
            .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM column_sort_modes WHERE column_id = {column}")
            .SingleAsync(Cancellation));

        (await owner.DeleteColumnAsync(key, column)).EnsureSuccessStatusCode();
        (await count()).ShouldBe(1);

        (await owner.PurgeColumnAsync(key, column)).EnsureSuccessStatusCode();
        (await count()).ShouldBe(0);
    }

    private static async Task<JsonElement> SummaryAsync(Browser browser, string key)
    {
        var projects = await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects", Cancellation);
        return projects.EnumerateArray().Single(project => project.GetProperty("key").GetString() == key);
    }

    private static async Task<List<Guid>> ColumnIdsAsync(Browser browser, string key) =>
        [.. (await browser.ReadBoardAsync(key)).GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("id").GetGuid())];

    private Task<int> StateCountAsync(Guid projectId, Guid userId) =>
        app.QueryAsAppAsync(db => db.Database
            .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM project_user_states WHERE project_id = {projectId} AND user_id = {userId}")
            .SingleAsync(Cancellation));

    /// <summary>A project of the Super Admin's, with them signed in as its Owner.</summary>
    private async Task<(Browser Owner, string Key, Guid ProjectId)> ProjectAsync()
    {
        var owner = app.CreateBrowser();
        await owner.SignInAsync(FloweApp.SuperAdmin);
        var project = await owner.CreateProjectAsync($"Personal {Interlocked.Increment(ref _sequence)}");
        return (owner, project.GetProperty("key").GetString()!, project.GetProperty("id").GetGuid());
    }

    /// <summary>A new user, signed in, who is a member of the project with the role.</summary>
    private async Task<(Browser Browser, Guid Id)> MemberAsync(Guid projectId, string role = "Member")
    {
        var user = await app.CreateUserAsync($"pps{Interlocked.Increment(ref _sequence)}");
        var browser = app.CreateBrowser();
        await browser.SignInAsync(user);
        var id = await app.UserIdAsync(user.Username);
        await JoinAsync(projectId, id, role);
        return (browser, id);
    }

    private Task<int> JoinAsync(Guid projectId, Guid userId, string role = "Member")
    {
        var roleId = Flowe.Domain.Projects.ProjectRole.BuiltIn.Single(builtIn => builtIn.Name == role).Id;
        return app.ExecuteAsAppAsync($"INSERT INTO project_members (project_id, user_id, role_id, joined_at) VALUES ({projectId}, {userId}, {roleId}, now())");
    }
}
