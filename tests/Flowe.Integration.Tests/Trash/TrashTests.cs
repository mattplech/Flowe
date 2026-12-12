// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Trash;

/// <summary>
/// Requirements §8.8 through the API: deleting moves tasks, columns and tags to the trash, a
/// column takes its tasks with it, restoring brings back what went together, what each member sees
/// there follows their permissions, and permanent deletion removes the rows (architecture: Soft
/// delete, trash and archive).
/// </summary>
public sealed class TrashTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static int _sequence;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_column_in_the_trash_takes_its_tasks_and_its_restore_brings_back_only_those_deleted_with_it()
    {
        var (owner, key, _, _) = await ProjectAsync();
        var review = await AddColumnAsync(owner, key);
        var alone = await TaskAsync(owner, key, review, "Deleted on its own");
        var together = await TaskAsync(owner, key, review, "Deleted with the column");
        (await owner.DeleteTaskAsync(alone)).EnsureSuccessStatusCode();
        (await owner.DeleteColumnAsync(key, review)).EnsureSuccessStatusCode();

        var board = await owner.ReadBoardAsync(key);
        ColumnIds(board).ShouldNotContain(review);
        TaskKeys(board).ShouldNotContain(together);
        (await owner.GetTaskAsync(together)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (await owner.RestoreColumnAsync(key, review)).StatusCode.ShouldBe(HttpStatusCode.OK);

        board = await owner.ReadBoardAsync(key);
        ColumnIds(board).ShouldContain(review);
        TaskKeys(board).ShouldContain(together);
        TaskKeys(board).ShouldNotContain(alone);
        var trash = await TrashAsync(owner, key);
        var column = trash.GetProperty("columns").EnumerateArray().ShouldHaveSingleItem();
        column.GetProperty("id").GetGuid().ShouldBe(review);
        column.GetProperty("deleted").ValueKind.ShouldBe(JsonValueKind.Null);
        column.GetProperty("tasks").EnumerateArray().Select(task => task.GetProperty("key").GetString()).ShouldBe([alone]);
    }

    [Fact]
    public async Task Each_member_sees_in_the_trash_what_their_permissions_let_them()
    {
        var (owner, key, projectId, toDo) = await ProjectAsync();
        var review = await AddColumnAsync(owner, key);
        var inReview = await TaskAsync(owner, key, review, "In the deleted column");
        var onItsOwn = await TaskAsync(owner, key, toDo, "Deleted on its own");
        var tag = await owner.CreateTagAsync(key, "Legacy");
        (await owner.AddTaskTagAsync(onItsOwn, tag)).EnsureSuccessStatusCode();
        (await owner.DeleteColumnAsync(key, review)).EnsureSuccessStatusCode();
        (await owner.DeleteTaskAsync(onItsOwn)).EnsureSuccessStatusCode();
        (await owner.DeleteTagAsync(key, tag)).EnsureSuccessStatusCode();
        using var admin = await SignedInMemberAsync(projectId, ProjectRole.Admin);
        using var member = await SignedInMemberAsync(projectId, ProjectRole.Member);
        using var viewer = await SignedInMemberAsync(projectId, ProjectRole.Viewer);

        var adminTrash = await TrashAsync(admin, key);
        var memberTrash = await TrashAsync(member, key);
        var viewerTrash = await TrashAsync(viewer, key);

        // Board order: To Do holds the task deleted on its own; the deleted column comes after it.
        adminTrash.GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("id").GetGuid()).ShouldBe([toDo, review]);
        var deletedColumn = adminTrash.GetProperty("columns")[1];
        var withColumn = deletedColumn.GetProperty("tasks").EnumerateArray().ShouldHaveSingleItem();
        (withColumn.GetProperty("key").GetString(), withColumn.GetProperty("deletedWithColumn").GetBoolean()).ShouldBe((inReview, true));
        withColumn.GetProperty("deleted").GetProperty("at").GetDateTimeOffset()
            .ShouldBe(deletedColumn.GetProperty("deleted").GetProperty("at").GetDateTimeOffset());
        var deleted = deletedColumn.GetProperty("deleted");
        deleted.GetProperty("by").GetProperty("username").GetString().ShouldBe(FloweApp.SuperAdmin.Username);
        (deleted.GetProperty("purgeAt").GetDateTimeOffset() - deleted.GetProperty("at").GetDateTimeOffset()).ShouldBe(TimeSpan.FromDays(30));
        var ownTask = adminTrash.GetProperty("columns")[0].GetProperty("tasks").EnumerateArray().ShouldHaveSingleItem();
        ownTask.GetProperty("tags").EnumerateArray().ShouldHaveSingleItem().GetProperty("inTrash").GetBoolean().ShouldBeTrue();
        var deletedTag = adminTrash.GetProperty("tags").EnumerateArray().ShouldHaveSingleItem();
        (deletedTag.GetProperty("name").GetString(), deletedTag.GetProperty("taskCount").GetInt32()).ShouldBe(("Legacy", 1));

        // A Member can't manage columns, so neither the deleted column nor its tasks show.
        memberTrash.GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("id").GetGuid()).ShouldBe([toDo]);
        memberTrash.GetProperty("tags").GetArrayLength().ShouldBe(1);
        (await member.RestoreTaskAsync(inReview, toDo)).StatusCode.ShouldBe(HttpStatusCode.NotFound);

        (viewerTrash.GetProperty("columns").GetArrayLength(), viewerTrash.GetProperty("tags").GetArrayLength()).ShouldBe((0, 0));
    }

    [Fact]
    public async Task A_task_whose_column_is_in_the_trash_is_restored_to_another_column_or_after_its_column()
    {
        var (owner, key, _, _) = await ProjectAsync();
        var board = await owner.ReadBoardAsync(key);
        var done = board.GetProperty("columns")[2].GetProperty("id").GetGuid();
        var doneTask = await TaskAsync(owner, key, done, "Already in Done");
        var review = await AddColumnAsync(owner, key);
        var task = await TaskAsync(owner, key, review, "Hero illustration");
        (await owner.DeleteColumnAsync(key, review)).EnsureSuccessStatusCode();

        using (var alone = await owner.RestoreTaskAsync(task))
        {
            alone.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await alone.ReadErrorCodeAsync()).ShouldBe("task.column_in_trash");
        }

        using var restored = await owner.RestoreTaskAsync(task, done);
        var summary = await restored.Content.ReadFromJsonAsync<JsonElement>(Cancellation);

        restored.StatusCode.ShouldBe(HttpStatusCode.OK);
        summary.GetProperty("columnId").GetGuid().ShouldBe(done);
        summary.GetProperty("completedAt").ValueKind.ShouldBe(JsonValueKind.String);
        TaskKeys(await owner.ReadBoardAsync(key)).ShouldBe([doneTask, task]);
    }

    [Fact]
    public async Task A_restored_task_returns_to_its_place()
    {
        var (owner, key, _, toDo) = await ProjectAsync();
        var first = await TaskAsync(owner, key, toDo, "First");
        var second = await TaskAsync(owner, key, toDo, "Second");
        var third = await TaskAsync(owner, key, toDo, "Third");
        (await owner.DeleteTaskAsync(second)).EnsureSuccessStatusCode();
        await TaskAsync(owner, key, toDo, "Fourth");

        (await owner.RestoreTaskAsync(second)).EnsureSuccessStatusCode();
        (await owner.RestoreTaskAsync(second)).EnsureSuccessStatusCode();

        TaskKeys(await owner.ReadBoardAsync(key)).ShouldBe([$"{key}-4", third, second, first]);
    }

    [Fact]
    public async Task Names_in_the_trash_stay_taken_and_nothing_goes_into_a_column_in_the_trash()
    {
        var (owner, key, _, toDo) = await ProjectAsync();
        var first = await AddColumnAsync(owner, key);
        var task = await TaskAsync(owner, key, toDo, "Waiting");
        (await owner.DeleteColumnAsync(key, first)).EnsureSuccessStatusCode();

        (await owner.AddColumnAsync(key)).GetProperty("name").GetString().ShouldBe("Column 2");
        using (var renamed = await owner.UpdateColumnAsync(key, toDo, new { name = "column 1" }))
        {
            var problem = await renamed.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
            renamed.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            problem.GetProperty("code").GetString().ShouldBe("column.name_in_trash");
            (problem.GetProperty("current").GetProperty("id").GetGuid(), problem.GetProperty("current").GetProperty("name").GetString())
                .ShouldBe((first, "Column 1"));
        }

        using (var moved = await owner.MoveTaskAsync(task, first))
        {
            (await moved.ReadErrorCodeAsync()).ShouldBe("column.not_found");
        }

        using (var created = await owner.TryCreateTaskAsync(key, new { columnId = first, title = "Into the trash" }))
        {
            (await created.ReadErrorCodeAsync()).ShouldBe("column.not_found");
        }

        using var updated = await owner.UpdateColumnAsync(key, first, new { name = "Renamed in the trash" });
        (await updated.ReadErrorCodeAsync()).ShouldBe("column.not_found");
    }

    [Fact]
    public async Task Deleting_permanently_needs_PurgeTrash_and_a_column_takes_every_task_in_it()
    {
        var (owner, key, projectId, toDo) = await ProjectAsync();
        var review = await AddColumnAsync(owner, key);
        var alone = await TaskAsync(owner, key, review, "Deleted on its own first");
        var together = await TaskAsync(owner, key, review, "Deleted with the column");
        var onBoard = await TaskAsync(owner, key, toDo, "Still on the board");
        (await owner.DeleteTaskAsync(alone)).EnsureSuccessStatusCode();
        (await owner.DeleteColumnAsync(key, review)).EnsureSuccessStatusCode();
        using var member = await SignedInMemberAsync(projectId, ProjectRole.Member);

        (await member.PurgeColumnAsync(key, review)).StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await (await owner.PurgeTaskAsync(onBoard)).ReadErrorCodeAsync()).ShouldBe("task.not_found");
        (await owner.PurgeColumnAsync(key, review)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await app.QueryAsAppAsync(db => db.Tasks.IgnoreQueryFilters().CountAsync(task => task.ColumnId == review, Cancellation))).ShouldBe(0);
        (await app.QueryAsAppAsync(db => db.Columns.IgnoreQueryFilters().AnyAsync(column => column.Id == review, Cancellation))).ShouldBeFalse();
        (await (await owner.RestoreTaskAsync(together, toDo)).ReadErrorCodeAsync()).ShouldBe("task.not_found");
    }

    [Fact]
    public async Task Empty_trash_deletes_what_the_user_sees_there_permanently()
    {
        var (owner, key, projectId, toDo) = await ProjectAsync();
        var review = await AddColumnAsync(owner, key);
        await TaskAsync(owner, key, review, "In the column");
        var task = await TaskAsync(owner, key, toDo, "On its own");
        var tag = await owner.CreateTagAsync(key, "Legacy");
        (await owner.DeleteColumnAsync(key, review)).EnsureSuccessStatusCode();
        (await owner.DeleteTaskAsync(task)).EnsureSuccessStatusCode();
        (await owner.DeleteTagAsync(key, tag)).EnsureSuccessStatusCode();

        using var emptied = await owner.EmptyTrashAsync(key);
        var counts = await emptied.Content.ReadFromJsonAsync<JsonElement>(Cancellation);

        (counts.GetProperty("columns").GetInt32(), counts.GetProperty("tasks").GetInt32(), counts.GetProperty("tags").GetInt32()).ShouldBe((1, 1, 1));
        var trash = await TrashAsync(owner, key);
        (trash.GetProperty("columns").GetArrayLength(), trash.GetProperty("tags").GetArrayLength()).ShouldBe((0, 0));
        var purged = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == projectId && entry.Action.EndsWith(".purged"))
            .Select(entry => entry.Action)
            .ToListAsync(Cancellation));
        purged.Order().ShouldBe(["column.purged", "tag.purged", "task.purged"]);
    }

    private static List<Guid> ColumnIds(JsonElement board) =>
        [.. board.GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("id").GetGuid())];

    private static List<string> TaskKeys(JsonElement board) =>
        [.. board.GetProperty("tasks").EnumerateArray().Select(task => task.GetProperty("key").GetString()!)];

    private static async Task<Guid> AddColumnAsync(Browser owner, string key) =>
        (await owner.AddColumnAsync(key)).GetProperty("id").GetGuid();

    private static async Task<string> TaskAsync(Browser owner, string key, Guid column, string title) =>
        (await owner.CreateTaskAsync(key, column, title)).GetProperty("key").GetString()!;

    private static async Task<JsonElement> TrashAsync(Browser browser, string key)
    {
        using var response = await browser.GetTrashAsync(key);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
    }

    private async Task<(Browser Owner, string Key, Guid ProjectId, Guid Column)> ProjectAsync()
    {
        var owner = app.CreateBrowser();
        await owner.SignInAsync(FloweApp.SuperAdmin);
        var project = await owner.CreateProjectAsync($"Trash {Interlocked.Increment(ref _sequence)}");
        var key = project.GetProperty("key").GetString()!;
        var column = (await owner.ReadBoardAsync(key)).GetProperty("columns")[0].GetProperty("id").GetGuid();
        return (owner, key, project.GetProperty("id").GetGuid(), column);
    }

    private async Task<Browser> SignedInMemberAsync(Guid projectId, ProjectRole role)
    {
        var user = await app.CreateUserAsync($"trash{Interlocked.Increment(ref _sequence)}");
        await app.AddMemberAsync(projectId, user, role.Id);
        var browser = app.CreateBrowser();
        await browser.SignInAsync(user);
        return browser;
    }
}
