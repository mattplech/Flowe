// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Tasks;

/// <summary>
/// Requirements §8.3 through the API: who can be assigned, assignees on the board and in the task,
/// and that an assignee must be a member of the task's own project (architecture: Authorization).
/// </summary>
public sealed class AssigneeTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static int _sequence;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Assigning_a_member_shows_them_on_the_task_and_the_board_and_is_recorded()
    {
        var (owner, key, projectId, column) = await ProjectAsync();
        var memberId = await MemberAsync(projectId, ProjectRole.Member);
        var task = (await owner.CreateTaskAsync(key, column, "Pricing page")).GetProperty("key").GetString()!;

        var assigned = await ReadAsync(await owner.AddAssigneeAsync(task, memberId));
        await ReadAsync(await owner.AddAssigneeAsync(task, memberId));

        var assignee = assigned.GetProperty("assignees").EnumerateArray().ShouldHaveSingleItem();
        assignee.GetProperty("id").GetGuid().ShouldBe(memberId);
        assignee.GetProperty("username").GetString().ShouldStartWith("asg");
        var board = await owner.ReadBoardAsync(key);
        board.GetProperty("tasks")[0].GetProperty("assignees").EnumerateArray().Select(id => id.GetGuid()).ShouldBe([memberId]);
        board.GetProperty("members").EnumerateArray().Single(member => member.GetProperty("id").GetGuid() == memberId)
            .GetProperty("canBeAssigned").GetBoolean().ShouldBeTrue();
        var entries = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == projectId && entry.Action == ActivityActions.TaskAssigneeAdded)
            .ToListAsync(Cancellation));
        entries.ShouldHaveSingleItem().TargetLabel.ShouldBe(task);
    }

    [Fact]
    public async Task Viewers_and_members_of_other_projects_can_not_be_assigned()
    {
        var (owner, key, projectId, column) = await ProjectAsync();
        var viewerId = await MemberAsync(projectId, ProjectRole.Viewer);
        var (_, _, otherProjectId, _) = await ProjectAsync();
        var outsiderId = await MemberAsync(otherProjectId, ProjectRole.Member);
        var task = (await owner.CreateTaskAsync(key, column, "Pricing page")).GetProperty("key").GetString()!;

        using (var viewer = await owner.AddAssigneeAsync(task, viewerId))
        {
            viewer.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await viewer.ReadErrorCodeAsync()).ShouldBe("task.assignee_not_assignable");
        }

        using var outsider = await owner.AddAssigneeAsync(task, outsiderId);
        outsider.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await outsider.ReadErrorCodeAsync()).ShouldBe("member.not_found");
    }

    [Fact]
    public async Task A_new_task_is_created_with_its_assignees_together()
    {
        var (owner, key, projectId, column) = await ProjectAsync();
        var memberId = await MemberAsync(projectId, ProjectRole.Member);
        var viewerId = await MemberAsync(projectId, ProjectRole.Viewer);

        var created = await ReadAsync(await owner.TryCreateTaskAsync(key, new { columnId = column, title = "Together", assignees = new[] { memberId } }));

        created.GetProperty("assignees").EnumerateArray().Select(person => person.GetProperty("id").GetGuid()).ShouldBe([memberId]);
        using var refused = await owner.TryCreateTaskAsync(key, new { columnId = column, title = "Refused", assignees = new[] { memberId, viewerId } });
        (await refused.ReadErrorCodeAsync()).ShouldBe("task.assignee_not_assignable");
        (await owner.ReadBoardAsync(key)).GetProperty("tasks").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task Unassigning_removes_the_assignee_and_unassigning_twice_changes_nothing()
    {
        var (owner, key, projectId, column) = await ProjectAsync();
        var memberId = await MemberAsync(projectId, ProjectRole.Member);
        var task = (await ReadAsync(await owner.TryCreateTaskAsync(key, new { columnId = column, title = "Assigned", assignees = new[] { memberId } })))
            .GetProperty("key").GetString()!;

        var removed = await ReadAsync(await owner.RemoveAssigneeAsync(task, memberId));
        var again = await ReadAsync(await owner.RemoveAssigneeAsync(task, memberId));

        removed.GetProperty("assignees").GetArrayLength().ShouldBe(0);
        again.GetProperty("revision").GetInt64().ShouldBe(removed.GetProperty("revision").GetInt64());
    }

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
        var project = await owner.CreateProjectAsync($"Assigned {Interlocked.Increment(ref _sequence)}");
        var key = project.GetProperty("key").GetString()!;
        var column = (await owner.ReadBoardAsync(key)).GetProperty("columns")[0].GetProperty("id").GetGuid();
        return (owner, key, project.GetProperty("id").GetGuid(), column);
    }

    private async Task<Guid> MemberAsync(Guid projectId, ProjectRole role)
    {
        var user = await app.CreateUserAsync($"asg{Interlocked.Increment(ref _sequence)}");
        await app.AddMemberAsync(projectId, user, role.Id);
        return await app.UserIdAsync(user.Username);
    }
}
