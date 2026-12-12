// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Tags;

/// <summary>
/// Requirements §8.6 through the API: tags of a project's tasks, their names, adding them to tasks
/// and deleting them, and that a tag belongs to its own project (architecture: Authorization).
/// </summary>
public sealed class TagTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static int _sequence;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_created_tag_is_listed_and_on_the_board_in_the_order_tags_were_created()
    {
        var (owner, key, projectId, _) = await ProjectAsync();

        var marketing = await owner.CreateTagAsync(key, "Marketing", "amber");
        var content = await owner.CreateTagAsync(key, "Content", "green");

        var listed = await ReadAsync(await owner.ListTagsAsync(key));
        listed.EnumerateArray().Select(tag => tag.GetProperty("id").GetGuid()).ShouldBe([marketing, content]);
        listed[0].GetProperty("color").GetString().ShouldBe("amber");
        listed[0].GetProperty("version").GetInt32().ShouldBe(1);
        (await owner.ReadBoardAsync(key)).GetProperty("tags").EnumerateArray().Select(tag => tag.GetProperty("name").GetString())
            .ShouldBe(["Marketing", "Content"]);
        (await ActionsAsync(projectId)).ShouldBe([ActivityActions.TagCreated, ActivityActions.TagCreated]);
    }

    [Fact]
    public async Task Names_are_unique_within_the_project_regardless_of_letter_case_but_not_across_projects()
    {
        var (owner, key, _, _) = await ProjectAsync();
        var (_, otherKey, _, _) = await ProjectAsync(owner);
        await owner.CreateTagAsync(key, "Design");
        var frontend = await owner.CreateTagAsync(key, "Frontend");

        using (var taken = await owner.TryCreateTagAsync(key, "DESIGN"))
        {
            taken.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await taken.ReadErrorCodeAsync()).ShouldBe("tag.name_taken");
        }

        using (var renamed = await owner.UpdateTagAsync(key, frontend, new { name = "design" }))
        {
            (await renamed.ReadErrorCodeAsync()).ShouldBe("tag.name_taken");
        }

        await owner.CreateTagAsync(otherKey, "Design");
    }

    [Fact]
    public async Task Renaming_and_recoloring_a_tag_checks_its_version()
    {
        var (owner, key, projectId, _) = await ProjectAsync();
        var tag = await owner.CreateTagAsync(key, "Design", "rose");

        var updated = await ReadAsync(await owner.UpdateTagAsync(key, tag, new { name = "UX", color = "violet", version = 1 }));
        using var stale = await owner.UpdateTagAsync(key, tag, new { name = "Late", version = 1 });

        (updated.GetProperty("name").GetString(), updated.GetProperty("color").GetString(), updated.GetProperty("version").GetInt32())
            .ShouldBe(("UX", "violet", 2));
        stale.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await stale.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        problem.GetProperty("code").GetString().ShouldBe("concurrency.conflict");
        problem.GetProperty("current").GetProperty("name").GetString().ShouldBe("UX");
        (await ActionsAsync(projectId)).ShouldBe([ActivityActions.TagCreated, ActivityActions.TagRenamed, ActivityActions.TagRecolored]);
    }

    [Fact]
    public async Task Tags_added_to_a_task_are_shown_in_the_order_they_were_added_and_recorded()
    {
        var (owner, key, projectId, column) = await ProjectAsync();
        var design = await owner.CreateTagAsync(key, "Design");
        var copy = await owner.CreateTagAsync(key, "Copy");
        var task = (await owner.CreateTaskAsync(key, column, "Pricing page")).GetProperty("key").GetString()!;

        await ReadAsync(await owner.AddTaskTagAsync(task, copy));
        var added = await ReadAsync(await owner.AddTaskTagAsync(task, design));
        var again = await ReadAsync(await owner.AddTaskTagAsync(task, design));

        added.GetProperty("tags").EnumerateArray().Select(tag => tag.GetProperty("name").GetString()).ShouldBe(["Copy", "Design"]);
        again.GetProperty("revision").GetInt64().ShouldBe(added.GetProperty("revision").GetInt64());
        (await owner.ReadBoardAsync(key)).GetProperty("tasks")[0].GetProperty("tags").EnumerateArray().Select(id => id.GetGuid())
            .ShouldBe([copy, design]);
        var entries = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == projectId && entry.Action == ActivityActions.TaskTagAdded)
            .OrderBy(entry => entry.OccurredAt)
            .ToListAsync(Cancellation));
        entries.Select(entry => entry.TargetLabel).ShouldBe([task, task]);
        entries[0].Changes.ShouldNotBeNull().ShouldContain("Copy");
    }

    [Fact]
    public async Task Removing_a_tag_from_a_task_and_removing_it_twice_changes_nothing_more()
    {
        var (owner, key, _, column) = await ProjectAsync();
        var design = await owner.CreateTagAsync(key, "Design");
        var task = (await ReadAsync(await owner.TryCreateTaskAsync(key, new { columnId = column, title = "Tagged", tags = new[] { design } })))
            .GetProperty("key").GetString()!;

        var removed = await ReadAsync(await owner.RemoveTaskTagAsync(task, design));
        var again = await ReadAsync(await owner.RemoveTaskTagAsync(task, design));

        removed.GetProperty("tags").GetArrayLength().ShouldBe(0);
        again.GetProperty("revision").GetInt64().ShouldBe(removed.GetProperty("revision").GetInt64());
    }

    [Fact]
    public async Task A_new_task_gets_its_tags_together_and_a_tag_of_another_project_is_not_found()
    {
        var (owner, key, _, column) = await ProjectAsync();
        var (_, otherKey, _, _) = await ProjectAsync(owner);
        var design = await owner.CreateTagAsync(key, "Design");
        var foreign = await owner.CreateTagAsync(otherKey, "Foreign");

        var created = await ReadAsync(await owner.TryCreateTaskAsync(key, new { columnId = column, title = "Together", tags = new[] { design } }));
        using var refused = await owner.TryCreateTaskAsync(key, new { columnId = column, title = "Refused", tags = new[] { design, foreign } });
        var task = created.GetProperty("key").GetString()!;
        using var smuggled = await owner.AddTaskTagAsync(task, foreign);

        created.GetProperty("tags").EnumerateArray().Select(tag => tag.GetProperty("id").GetGuid()).ShouldBe([design]);
        (await refused.ReadErrorCodeAsync()).ShouldBe("tag.not_found");
        smuggled.StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await smuggled.ReadErrorCodeAsync()).ShouldBe("tag.not_found");
        (await owner.ReadBoardAsync(key)).GetProperty("tasks").GetArrayLength().ShouldBe(1);
    }

    [Fact]
    public async Task A_tag_in_the_trash_is_hidden_from_every_task_and_comes_back_with_its_places()
    {
        var (owner, key, projectId, column) = await ProjectAsync();
        var design = await owner.CreateTagAsync(key, "Design");
        var task = (await ReadAsync(await owner.TryCreateTaskAsync(key, new { columnId = column, title = "Tagged", tags = new[] { design } })))
            .GetProperty("key").GetString()!;

        using (var deleted = await owner.DeleteTagAsync(key, design))
        {
            deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var again = await owner.DeleteTagAsync(key, design))
        {
            (await again.ReadErrorCodeAsync()).ShouldBe("tag.not_found");
        }

        (await TagsOfAsync(owner, task)).ShouldBe(0);
        (await owner.ReadBoardAsync(key)).GetProperty("tags").GetArrayLength().ShouldBe(0);
        (await app.QueryAsAppAsync(db => db.TaskTags.CountAsync(row => row.TagId == design, Cancellation))).ShouldBe(1);

        (await owner.RestoreTagAsync(key, design)).EnsureSuccessStatusCode();
        (await TagsOfAsync(owner, task)).ShouldBe(1);
        (await ActionsAsync(projectId)).ShouldContain(ActivityActions.TagDeleted);
        (await ActionsAsync(projectId)).ShouldContain(ActivityActions.TagRestored);
    }

    [Fact]
    public async Task Creating_a_tag_with_the_name_of_one_in_the_trash_restores_it_and_renaming_to_it_is_refused()
    {
        var (owner, key, _, column) = await ProjectAsync();
        var design = await owner.CreateTagAsync(key, "Design", "rose");
        var copy = await owner.CreateTagAsync(key, "Copy");
        var task = (await ReadAsync(await owner.TryCreateTaskAsync(key, new { columnId = column, title = "Tagged", tags = new[] { design } })))
            .GetProperty("key").GetString()!;
        (await owner.DeleteTagAsync(key, design)).EnsureSuccessStatusCode();

        using (var renamed = await owner.UpdateTagAsync(key, copy, new { name = "design" }))
        {
            var problem = await renamed.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
            renamed.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            problem.GetProperty("code").GetString().ShouldBe("tag.name_in_trash");
            problem.GetProperty("current").GetProperty("id").GetGuid().ShouldBe(design);
        }

        using var created = await owner.TryCreateTagAsync(key, "DESIGN", "teal");
        var restored = await ReadAsync(created);

        created.StatusCode.ShouldBe(HttpStatusCode.Created);
        (restored.GetProperty("id").GetGuid(), restored.GetProperty("name").GetString(), restored.GetProperty("color").GetString())
            .ShouldBe((design, "DESIGN", "teal"));
        (await TagsOfAsync(owner, task)).ShouldBe(1);
    }

    [Fact]
    public async Task Deleting_a_tag_permanently_removes_it_from_every_task_and_is_browser_only_destructive_work()
    {
        var (owner, key, projectId, column) = await ProjectAsync();
        var design = await owner.CreateTagAsync(key, "Design");
        await owner.TryCreateTaskAsync(key, new { columnId = column, title = "Tagged", tags = new[] { design } });

        using (var notInTrash = await owner.PurgeTagAsync(key, design))
        {
            (await notInTrash.ReadErrorCodeAsync()).ShouldBe("tag.not_found");
        }

        (await owner.DeleteTagAsync(key, design)).EnsureSuccessStatusCode();
        (await owner.PurgeTagAsync(key, design)).StatusCode.ShouldBe(HttpStatusCode.NoContent);

        (await app.QueryAsAppAsync(db => db.TaskTags.CountAsync(row => row.TagId == design, Cancellation))).ShouldBe(0);
        (await ActionsAsync(projectId)).ShouldContain(ActivityActions.TagPurged);
        using var created = await owner.TryCreateTagAsync(key, "Design");
        (await ReadAsync(created)).GetProperty("id").GetGuid().ShouldNotBe(design);
    }

    private static async Task<int> TagsOfAsync(Browser browser, string task)
    {
        using var read = await browser.GetTaskAsync(task);
        return (await read.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("tags").GetArrayLength();
    }

    [Fact]
    public async Task Members_manage_tags_and_viewers_only_see_them()
    {
        var (owner, key, projectId, _) = await ProjectAsync();
        var tag = await owner.CreateTagAsync(key, "Design");
        using var member = await SignedInMemberAsync(projectId, ProjectRole.Member);
        using var viewer = await SignedInMemberAsync(projectId, ProjectRole.Viewer);

        await member.CreateTagAsync(key, "Copy");
        (await ReadAsync(await member.UpdateTagAsync(key, tag, new { color = "teal" }))).GetProperty("color").GetString().ShouldBe("teal");
        using var refused = await viewer.TryCreateTagAsync(key, "Viewer's");
        var listed = await ReadAsync(await viewer.ListTagsAsync(key));

        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        listed.GetArrayLength().ShouldBe(2);
    }

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync(Cancellation));
            return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        }
    }

    private Task<List<string>> ActionsAsync(Guid projectId) =>
        app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == projectId && entry.Action.StartsWith("tag."))
            .OrderBy(entry => entry.OccurredAt)
            .ThenBy(entry => entry.Id)
            .Select(entry => entry.Action)
            .ToListAsync(Cancellation));

    private async Task<(Browser Owner, string Key, Guid ProjectId, Guid Column)> ProjectAsync(Browser? owner = null)
    {
        if (owner is null)
        {
            owner = app.CreateBrowser();
            await owner.SignInAsync(FloweApp.SuperAdmin);
        }

        var project = await owner.CreateProjectAsync($"Tagged {Interlocked.Increment(ref _sequence)}");
        var key = project.GetProperty("key").GetString()!;
        var column = (await owner.ReadBoardAsync(key)).GetProperty("columns")[0].GetProperty("id").GetGuid();
        return (owner, key, project.GetProperty("id").GetGuid(), column);
    }

    private async Task<Browser> SignedInMemberAsync(Guid projectId, ProjectRole role)
    {
        var user = await app.CreateUserAsync($"tag{Interlocked.Increment(ref _sequence)}");
        await app.AddMemberAsync(projectId, user, role.Id);
        var browser = app.CreateBrowser();
        await browser.SignInAsync(user);
        return browser;
    }
}
