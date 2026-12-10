// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Projects;

/// <summary>
/// Requirements §7.1 through the API: Project details, the project settings, ownership transfer
/// and deletion, with re-authentication (§6.4) and the logs they write (§10.1, §10.2).
/// </summary>
public sealed class ProjectSettingsTests(FakeClockFloweApp app) : IClassFixture<FakeClockFloweApp>, IAsyncLifetime
{
    private static int _sequence;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Project_details_show_the_Owner_the_creator_the_counts_and_the_users_permissions()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (viewer, _) = await MemberAsync(projectId, ProjectRole.Viewer);
        var column = (await owner.ReadBoardAsync(key)).GetProperty("columns")[0].GetProperty("id").GetGuid();
        await owner.CreateTaskAsync(key, column, "First");
        await owner.CreateTaskAsync(key, column, "Second");

        var details = await ReadAsync(await viewer.GetProjectAsync(key));

        details.GetProperty("key").GetString().ShouldBe(key);
        details.GetProperty("owner").GetProperty("username").GetString().ShouldBe(FloweApp.SuperAdmin.Username);
        details.GetProperty("createdBy").GetProperty("username").GetString().ShouldBe(FloweApp.SuperAdmin.Username);
        details.GetProperty("memberCount").GetInt32().ShouldBe(2);
        details.GetProperty("taskCount").GetInt32().ShouldBe(2);
        details.GetProperty("version").GetInt32().ShouldBe(1);
        details.GetProperty("permissions").EnumerateArray().Select(permission => permission.GetString()).ShouldBe(["view"]);
        (await ReadAsync(await owner.GetProjectAsync(key))).GetProperty("permissions").EnumerateArray()
            .Select(permission => permission.GetString()).ShouldContain("manageProject");

        // The home page's cards count the same tasks, and carry the permissions for their options menu.
        var card = (await ReadAsync(await owner.Http.GetAsync("/api/v1/projects", Cancellation))).EnumerateArray()
            .Single(project => project.GetProperty("key").GetString() == key);
        card.GetProperty("taskCount").GetInt32().ShouldBe(2);
        card.GetProperty("permissions").EnumerateArray().Select(permission => permission.GetString()).ShouldContain("manageProject");
    }

    [Fact]
    public async Task The_Owner_changes_the_name_description_and_color_but_never_the_key()
    {
        var (owner, key, projectId) = await ProjectAsync();

        var updated = await ReadAsync(await owner.UpdateProjectAsync(
            key,
            new { name = "Website relaunch", description = "The **plan**", color = "rose", version = 1 }));

        updated.GetProperty("name").GetString().ShouldBe("Website relaunch");
        updated.GetProperty("description").GetString().ShouldBe("The **plan**");
        updated.GetProperty("color").GetString().ShouldBe("rose");
        updated.GetProperty("key").GetString().ShouldBe(key);
        updated.GetProperty("version").GetInt32().ShouldBe(2);

        var changes = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == projectId && entry.Action == ActivityActions.ProjectUpdated)
            .Select(entry => entry.Changes)
            .SingleAsync(Cancellation));
        var fields = JsonDocument.Parse(changes!).RootElement.EnumerateArray().ToDictionary(change => change.GetProperty("field").GetString()!);
        fields["name"].GetProperty("newValue").GetString().ShouldBe("Website relaunch");
        fields["color"].GetProperty("oldValue").GetString().ShouldBe("teal");

        // The description is recorded as changed, without its text (requirements §10.1).
        fields["description"].GetProperty("oldValue").ValueKind.ShouldBe(JsonValueKind.Null);
        fields["description"].GetProperty("newValue").ValueKind.ShouldBe(JsonValueKind.Null);
    }

    [Fact]
    public async Task An_edit_made_on_an_older_version_is_refused_with_the_project_as_it_is_now()
    {
        var (owner, key, _) = await ProjectAsync();
        (await owner.UpdateProjectAsync(key, new { name = "Changed elsewhere", version = 1 })).Dispose();

        using var refused = await owner.UpdateProjectAsync(key, new { name = "Mine", version = 1 });

        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await refused.ReadProblemAsync();
        problem.GetProperty("code").GetString().ShouldBe("concurrency.conflict");
        problem.GetProperty("current").GetProperty("name").GetString().ShouldBe("Changed elsewhere");
    }

    [Fact]
    public async Task Transferring_ownership_makes_the_member_the_Owner_and_the_previous_Owner_an_Admin()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (viewer, viewerId) = await MemberAsync(projectId, ProjectRole.Viewer);

        using (var transferred = await owner.TransferOwnershipAsync(key, viewerId))
        {
            transferred.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        var members = await ReadAsync(await viewer.ListMembersAsync(key));
        members.EnumerateArray().Select(member => (member.GetProperty("username").GetString(), member.GetProperty("role").GetString()))
            .ShouldBe([(viewer.Username, "owner"), (FloweApp.SuperAdmin.Username, "admin")]);
        (await ReadAsync(await viewer.GetProjectAsync(key))).GetProperty("owner").GetProperty("id").GetGuid().ShouldBe(viewerId);

        var entry = await app.QueryAsAppAsync(db => db.ActivityLog
            .SingleAsync(entry => entry.ProjectId == projectId && entry.Action == ActivityActions.OwnershipTransferred, Cancellation));
        var change = JsonDocument.Parse(entry.Changes!).RootElement.EnumerateArray().ShouldHaveSingleItem();
        change.GetProperty("oldValue").GetString().ShouldBe(FloweApp.SuperAdmin.Username);
        change.GetProperty("newValue").GetString().ShouldBe(viewer.Username);

        // The previous Owner, now an Admin, can no longer manage the project.
        (await (await owner.TransferOwnershipAsync(key, viewerId)).ReadErrorCodeAsync()).ShouldBe("access.forbidden");
    }

    [Fact]
    public async Task Ownership_goes_only_to_another_member()
    {
        var (owner, key, _) = await ProjectAsync();
        var outsiderId = await app.UserIdAsync((await app.CreateUserAsync($"out{Interlocked.Increment(ref _sequence)}")).Username);

        (await (await owner.TransferOwnershipAsync(key, outsiderId)).ReadErrorCodeAsync()).ShouldBe("member.not_found");
        (await (await owner.TransferOwnershipAsync(key, await app.UserIdAsync(FloweApp.SuperAdmin.Username))).ReadErrorCodeAsync())
            .ShouldBe("member.already_owner");
    }

    [Fact]
    public async Task Deleting_removes_the_project_with_its_content_retires_its_key_and_is_audited()
    {
        var (owner, key, projectId) = await ProjectAsync();
        await MemberAsync(projectId, ProjectRole.Member);
        var column = (await owner.ReadBoardAsync(key)).GetProperty("columns")[0].GetProperty("id").GetGuid();
        await owner.CreateTaskAsync(key, column, "Doomed");

        using (var deleted = await owner.DeleteProjectAsync(key))
        {
            deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        (await owner.GetProjectAsync(key)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await app.QueryAsAppAsync(db => db.Tasks.IgnoreQueryFilters().CountAsync(task => task.ProjectId == projectId, Cancellation))).ShouldBe(0);
        (await app.QueryAsAppAsync(db => db.ActivityLog.CountAsync(entry => entry.ProjectId == projectId, Cancellation))).ShouldBe(0);
        (await (await owner.TryCreateProjectAsync("Reuse", key)).ReadErrorCodeAsync()).ShouldBe("project.key_unavailable");

        var audit = await app.QueryAsAppAsync(db => db.AuditLog
            .SingleAsync(entry => entry.Action == AuditActions.ProjectDeleted && entry.TargetProjectId == projectId, Cancellation));
        audit.TargetProjectKey.ShouldBe(key);
        audit.TargetProjectName.ShouldStartWith("Doomed ");
        audit.TargetRank.ShouldNotBeNull();
    }

    [Fact]
    public async Task Transferring_and_deleting_need_the_password_again_after_15_minutes()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (_, memberId) = await MemberAsync(projectId, ProjectRole.Member);
        app.FakeClock.Advance(TimeSpan.FromMinutes(15));

        (await (await owner.TransferOwnershipAsync(key, memberId)).ReadErrorCodeAsync()).ShouldBe("auth.reauthentication_required");
        (await (await owner.DeleteProjectAsync(key)).ReadErrorCodeAsync()).ShouldBe("auth.reauthentication_required");

        using (var confirmed = await owner.ReauthenticateAsync(FloweApp.SuperAdmin.Password))
        {
            confirmed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var deleted = await owner.DeleteProjectAsync(key);
        deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync(Cancellation));
            return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        }
    }

    /// <summary>A project of the Super Admin's, with them signed in as its Owner.</summary>
    private async Task<(Browser Owner, string Key, Guid ProjectId)> ProjectAsync()
    {
        var owner = app.CreateBrowser();
        await owner.SignInAsync(FloweApp.SuperAdmin);
        var project = await owner.CreateProjectAsync($"Doomed {Interlocked.Increment(ref _sequence)}");
        return (owner, project.GetProperty("key").GetString()!, project.GetProperty("id").GetGuid());
    }

    /// <summary>A new user, signed in, who is a member of the project with the role.</summary>
    private async Task<(NamedBrowser Browser, Guid Id)> MemberAsync(Guid projectId, ProjectRole role)
    {
        var user = await app.CreateUserAsync($"set{Interlocked.Increment(ref _sequence)}");
        await app.AddMemberAsync(projectId, user, role.Id);
        var browser = app.CreateBrowser();
        await browser.SignInAsync(user);
        return (new NamedBrowser(browser, user.Username), await app.UserIdAsync(user.Username));
    }

    /// <summary>A member's browser with their username, for comparing member lists.</summary>
    private sealed record NamedBrowser(Browser Browser, string Username)
    {
        public Task<HttpResponseMessage> GetProjectAsync(string project) => Browser.GetProjectAsync(project);

        public Task<HttpResponseMessage> ListMembersAsync(string project) => Browser.ListMembersAsync(project);
    }
}
