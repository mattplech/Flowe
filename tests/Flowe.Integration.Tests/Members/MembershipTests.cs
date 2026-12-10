// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Members;

/// <summary>
/// Requirements §7.3 and §7.4 through the API: invitations and their answers, user search, role
/// changes, removals and leaving, with the rank rules and the unassignments they bring.
/// </summary>
public sealed class MembershipTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static int _sequence;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task An_invited_user_joins_by_accepting_and_both_steps_are_recorded()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (invitee, inviteeId) = await UserAsync();

        var invitationId = await owner.InviteAsync(key, inviteeId, "member");

        var pending = await ReadAsync(await owner.ListProjectInvitationsAsync(key));
        pending.EnumerateArray().ShouldHaveSingleItem().GetProperty("role").GetString().ShouldBe("member");
        var own = await ReadAsync(await invitee.ListOwnInvitationsAsync());
        var invitation = own.EnumerateArray().ShouldHaveSingleItem();
        invitation.GetProperty("project").GetProperty("key").GetString().ShouldBe(key);
        invitation.GetProperty("invitedBy").GetProperty("username").GetString().ShouldBe(FloweApp.SuperAdmin.Username);
        (await invitee.GetBoardAsync(key)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        var joined = await ReadAsync(await invitee.AcceptInvitationAsync(invitationId));

        joined.GetProperty("key").GetString().ShouldBe(key);
        var board = await invitee.ReadBoardAsync(key);
        board.GetProperty("members").EnumerateArray().Select(member => member.GetProperty("role").GetString()).ShouldBe(["owner", "member"]);
        board.GetProperty("project").GetProperty("memberCount").GetInt32().ShouldBe(2);
        (await ReadAsync(await invitee.ListOwnInvitationsAsync())).GetArrayLength().ShouldBe(0);
        (await ActionsAsync(projectId)).ShouldBe([ActivityActions.ProjectCreated, ActivityActions.MemberInvited, ActivityActions.InvitationAccepted]);
    }

    [Fact]
    public async Task Declining_removes_the_invitation_and_the_user_can_be_invited_again()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (invitee, inviteeId) = await UserAsync();
        var invitationId = await owner.InviteAsync(key, inviteeId);

        (await invitee.DeclineInvitationAsync(invitationId)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await ReadAsync(await owner.ListProjectInvitationsAsync(key))).GetArrayLength().ShouldBe(0);
        (await ActionsAsync(projectId)).ShouldContain(ActivityActions.InvitationDeclined);
        await owner.InviteAsync(key, inviteeId);
    }

    [Fact]
    public async Task Only_the_invited_user_can_answer_an_invitation()
    {
        var (owner, key, _) = await ProjectAsync();
        var (_, inviteeId) = await UserAsync();
        var (other, _) = await UserAsync();
        var invitationId = await owner.InviteAsync(key, inviteeId);

        (await (await other.AcceptInvitationAsync(invitationId)).ReadErrorCodeAsync()).ShouldBe("invitation.not_found");
        (await (await other.DeclineInvitationAsync(invitationId)).ReadErrorCodeAsync()).ShouldBe("invitation.not_found");
        (await ReadAsync(await owner.ListProjectInvitationsAsync(key))).GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Members_invited_users_and_inactive_users_can_not_be_invited()
    {
        var (owner, key, _) = await ProjectAsync();
        var (_, inviteeId) = await UserAsync();
        var (_, inactiveId) = await UserAsync();
        await app.ExecuteAsAppAsync($"UPDATE users SET status = 'deactivated' WHERE id = {inactiveId}");
        await owner.InviteAsync(key, inviteeId);

        (await (await owner.TryInviteAsync(key, inviteeId)).ReadErrorCodeAsync()).ShouldBe("invitation.already_pending");
        (await (await owner.TryInviteAsync(key, await app.UserIdAsync(FloweApp.SuperAdmin.Username))).ReadErrorCodeAsync())
            .ShouldBe("member.already_member");
        (await (await owner.TryInviteAsync(key, inactiveId)).ReadErrorCodeAsync()).ShouldBe("user.not_found");
        (await (await owner.TryInviteAsync(key, Guid.NewGuid())).ReadErrorCodeAsync()).ShouldBe("user.not_found");
    }

    [Fact]
    public async Task An_Admin_offers_only_roles_below_Admin_and_leaves_Admin_invitations_alone()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (admin, _) = await MemberAsync(projectId, "Admin");
        var (_, firstId) = await UserAsync();
        var (_, secondId) = await UserAsync();
        var adminInvitation = await owner.InviteAsync(key, firstId, "admin");

        using (var refused = await admin.TryInviteAsync(key, secondId, "admin"))
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await refused.ReadErrorCodeAsync()).ShouldBe("member.rank_not_allowed");
        }

        (await (await admin.ChangeInvitationRoleAsync(key, adminInvitation, "viewer")).ReadErrorCodeAsync()).ShouldBe("member.rank_not_allowed");
        (await (await admin.RevokeInvitationAsync(key, adminInvitation)).ReadErrorCodeAsync()).ShouldBe("member.rank_not_allowed");

        var invitationId = await admin.InviteAsync(key, secondId, "viewer");
        var changed = await ReadAsync(await admin.ChangeInvitationRoleAsync(key, invitationId, "member"));
        changed.GetProperty("role").GetString().ShouldBe("member");
        (await admin.RevokeInvitationAsync(key, invitationId)).StatusCode.ShouldBe(HttpStatusCode.NoContent);
        (await ActionsAsync(projectId)).ShouldContain(ActivityActions.InvitationRevoked);
    }

    [Fact]
    public async Task The_search_finds_active_users_by_name_and_marks_members_and_invited_ones()
    {
        var (owner, key, _) = await ProjectAsync();
        var prefix = $"srch{Interlocked.Increment(ref _sequence)}";
        var available = await app.CreateUserAsync($"{prefix}a");
        var invited = await app.CreateUserAsync($"{prefix}b");
        var member = await app.CreateUserAsync($"{prefix}c");
        var inactive = await app.CreateUserAsync($"{prefix}d");
        await owner.InviteAsync(key, await app.UserIdAsync(invited.Username));
        await app.AddMemberAsync(await ProjectIdAsync(owner, key), member, Flowe.Domain.Projects.ProjectRole.Member.Id);
        await app.ExecuteAsAppAsync($"UPDATE users SET status = 'deactivated' WHERE username = {inactive.Username}");

        var found = await ReadAsync(await owner.SearchInviteesAsync(key, prefix.ToUpperInvariant()));

        found.EnumerateArray()
            .Select(invitee => (invitee.GetProperty("user").GetProperty("username").GetString(), invitee.GetProperty("status").GetString()))
            .ShouldBe([(available.Username, "available"), (invited.Username, "invited"), (member.Username, "member")]);
        (await ReadAsync(await owner.SearchInviteesAsync(key, "%"))).EnumerateArray()
            .ShouldAllBe(invitee => invitee.GetProperty("user").GetProperty("username").GetString()!.Contains('%'));
        (await (await owner.SearchInviteesAsync(key, " ")).ReadErrorCodeAsync()).ShouldBe("validation.failed");
    }

    [Fact]
    public async Task Making_a_member_a_Viewer_unassigns_them_from_every_task()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (_, memberId) = await MemberAsync(projectId, "Member");
        var (first, second) = (await TaskAsync(owner, key), await TaskAsync(owner, key));
        (await owner.AddAssigneeAsync(first, memberId)).EnsureSuccessStatusCode();
        (await owner.AddAssigneeAsync(second, memberId)).EnsureSuccessStatusCode();
        var before = await ReadAsync(await owner.GetTaskAsync(first));

        var changed = await ReadAsync(await owner.ChangeMemberRoleAsync(key, memberId, "viewer"));

        changed.GetProperty("role").GetString().ShouldBe("viewer");
        changed.GetProperty("canBeAssigned").GetBoolean().ShouldBeFalse();
        var after = await ReadAsync(await owner.GetTaskAsync(first));
        after.GetProperty("assignees").GetArrayLength().ShouldBe(0);
        after.GetProperty("revision").GetInt64().ShouldBeGreaterThan(before.GetProperty("revision").GetInt64());
        (await ReadAsync(await owner.GetTaskAsync(second))).GetProperty("assignees").GetArrayLength().ShouldBe(0);
        var entries = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == projectId && entry.Action == ActivityActions.TaskAssigneeRemoved)
            .Select(entry => entry.TargetLabel)
            .ToListAsync(Cancellation));
        entries.Order().ShouldBe(new[] { first, second }.Order());
        (await ActionsAsync(projectId)).ShouldContain(ActivityActions.MemberRoleChanged);
    }

    [Fact]
    public async Task Only_the_Owner_makes_someone_an_Admin_and_nobody_changes_their_own_role()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (admin, adminId) = await MemberAsync(projectId, "Admin");
        var (_, memberId) = await MemberAsync(projectId, "Member");

        (await (await admin.ChangeMemberRoleAsync(key, memberId, "admin")).ReadErrorCodeAsync()).ShouldBe("member.rank_not_allowed");
        (await (await admin.ChangeMemberRoleAsync(key, adminId, "member")).ReadErrorCodeAsync()).ShouldBe("member.rank_not_allowed");
        (await (await owner.ChangeMemberRoleAsync(key, memberId, "owner")).ReadErrorCodeAsync()).ShouldBe("member.rank_not_allowed");
        (await ReadAsync(await owner.ChangeMemberRoleAsync(key, memberId, "admin"))).GetProperty("role").GetString().ShouldBe("admin");
        (await (await owner.ChangeMemberRoleAsync(key, Guid.NewGuid(), "viewer")).ReadErrorCodeAsync()).ShouldBe("member.not_found");
    }

    [Fact]
    public async Task A_removed_member_loses_the_project_and_their_assignments()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (member, memberId) = await MemberAsync(projectId, "Member");
        var task = await TaskAsync(owner, key);
        (await owner.AddAssigneeAsync(task, memberId)).EnsureSuccessStatusCode();

        (await owner.RemoveMemberAsync(key, memberId)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await member.GetBoardAsync(key)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadAsync(await owner.GetTaskAsync(task))).GetProperty("assignees").GetArrayLength().ShouldBe(0);
        (await ActionsAsync(projectId)).ShouldContain(ActivityActions.MemberRemoved);
        (await (await owner.RemoveMemberAsync(key, await app.UserIdAsync(FloweApp.SuperAdmin.Username))).ReadErrorCodeAsync())
            .ShouldBe("member.rank_not_allowed");
    }

    [Fact]
    public async Task Members_leave_with_their_assignments_but_the_Owner_can_not_leave()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (member, memberId) = await MemberAsync(projectId, "Member");
        var task = await TaskAsync(owner, key);
        (await member.AddAssigneeAsync(task, memberId)).EnsureSuccessStatusCode();

        (await member.LeaveProjectAsync(key)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await member.GetBoardAsync(key)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await ReadAsync(await owner.GetTaskAsync(task))).GetProperty("assignees").GetArrayLength().ShouldBe(0);
        (await ActionsAsync(projectId)).ShouldContain(ActivityActions.MemberLeft);
        using var refused = await owner.LeaveProjectAsync(key);
        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await refused.ReadErrorCodeAsync()).ShouldBe("member.owner_cannot_leave");
    }

    [Fact]
    public async Task Viewers_see_the_members_but_not_the_pending_invitations()
    {
        var (owner, key, projectId) = await ProjectAsync();
        var (viewer, _) = await MemberAsync(projectId, "Viewer");
        var (_, inviteeId) = await UserAsync();
        await owner.InviteAsync(key, inviteeId);

        (await ReadAsync(await viewer.ListMembersAsync(key))).GetArrayLength().ShouldBe(2);
        (await (await viewer.ListProjectInvitationsAsync(key)).ReadErrorCodeAsync()).ShouldBe("access.forbidden");
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync(Cancellation));
            return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        }
    }

    private static async Task<Guid> ProjectIdAsync(Browser browser, string key) =>
        (await browser.ReadBoardAsync(key)).GetProperty("project").GetProperty("id").GetGuid();

    private static async Task<string> TaskAsync(Browser browser, string key)
    {
        var column = (await browser.ReadBoardAsync(key)).GetProperty("columns")[0].GetProperty("id").GetGuid();
        return (await browser.CreateTaskAsync(key, column, "Assigned work")).GetProperty("key").GetString()!;
    }

    /// <summary>A project of the Super Admin's, with them signed in as its Owner.</summary>
    private async Task<(Browser Owner, string Key, Guid ProjectId)> ProjectAsync()
    {
        var owner = app.CreateBrowser();
        await owner.SignInAsync(FloweApp.SuperAdmin);
        var project = await owner.CreateProjectAsync($"Team {Interlocked.Increment(ref _sequence)}");
        return (owner, project.GetProperty("key").GetString()!, project.GetProperty("id").GetGuid());
    }

    /// <summary>A new user, signed in, who isn't a member of anything.</summary>
    private async Task<(Browser Browser, Guid Id)> UserAsync()
    {
        var user = await app.CreateUserAsync($"mbr{Interlocked.Increment(ref _sequence)}");
        var browser = app.CreateBrowser();
        await browser.SignInAsync(user);
        return (browser, await app.UserIdAsync(user.Username));
    }

    /// <summary>A new user, signed in, who is a member of the project with the role.</summary>
    private async Task<(Browser Browser, Guid Id)> MemberAsync(Guid projectId, string role)
    {
        var (browser, id) = await UserAsync();
        var roleId = Flowe.Domain.Projects.ProjectRole.BuiltIn.Single(builtIn => builtIn.Name == role).Id;
        await app.ExecuteAsAppAsync($"INSERT INTO project_members (project_id, user_id, role_id, joined_at) VALUES ({projectId}, {id}, {roleId}, now())");
        return (browser, id);
    }

    private Task<List<string>> ActionsAsync(Guid projectId) =>
        app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == projectId)
            .OrderBy(entry => entry.OccurredAt)
            .ThenBy(entry => entry.Id)
            .Select(entry => entry.Action)
            .ToListAsync(Cancellation));
}
