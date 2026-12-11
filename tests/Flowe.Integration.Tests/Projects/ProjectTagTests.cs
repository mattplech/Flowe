// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Projects;

/// <summary>Requirements §7.1 through the API: project tags when creating a project, in its settings, on the home page and in Project details.</summary>
public sealed class ProjectTagTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static int _sequence;

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Project_tags_given_when_creating_a_project_are_saved_with_it_and_shown_in_order()
    {
        var owner = await OwnerAsync();

        var created = await ReadAsync(await owner.TryCreateProjectWithTagsAsync(
            $"Labelled {Next()}",
            [new { name = "Marketing", color = "amber" }, new { name = "Q1", color = "blue" }]));
        var key = created.GetProperty("key").GetString()!;

        Names(created).ShouldBe(["Marketing", "Q1"]);
        Names(await ReadAsync(await owner.GetProjectAsync(key))).ShouldBe(["Marketing", "Q1"]);
        using var list = await owner.Http.GetAsync("/api/v1/projects", Cancellation);
        var summary = (await list.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).EnumerateArray()
            .Single(project => project.GetProperty("key").GetString() == key);
        Names(summary).ShouldBe(["Marketing", "Q1"]);
        summary.GetProperty("tags")[0].GetProperty("color").GetString().ShouldBe("amber");
    }

    [Fact]
    public async Task A_new_project_refuses_duplicate_project_tag_names_and_more_than_20()
    {
        var owner = await OwnerAsync();

        using var duplicate = await owner.TryCreateProjectWithTagsAsync(
            $"Duplicate {Next()}",
            [new { name = "Design", color = "rose" }, new { name = "design", color = "blue" }]);
        using var tooMany = await owner.TryCreateProjectWithTagsAsync(
            $"Too many {Next()}",
            [.. Enumerable.Range(0, 21).Select(i => (object)new { name = $"T{i}", color = "blue" })]);

        duplicate.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await duplicate.ReadErrorCodeAsync()).ShouldBe("project_tag.name_taken");
        (await tooMany.ReadErrorCodeAsync()).ShouldBe("validation.failed");
    }

    [Fact]
    public async Task Project_tags_are_added_renamed_recolored_and_deleted_in_the_settings_and_recorded()
    {
        var owner = await OwnerAsync();
        var project = await owner.CreateProjectAsync($"Settings {Next()}");
        var key = project.GetProperty("key").GetString()!;
        var projectId = project.GetProperty("id").GetGuid();

        var design = await owner.CreateProjectTagAsync(key, "Design", "rose");
        using (var taken = await owner.TryCreateProjectTagAsync(key, "DESIGN"))
        {
            (await taken.ReadErrorCodeAsync()).ShouldBe("project_tag.name_taken");
        }

        var updated = await ReadAsync(await owner.UpdateProjectTagAsync(key, design, new { name = "UX", color = "teal", version = 1 }));
        using (var stale = await owner.UpdateProjectTagAsync(key, design, new { name = "Late", version = 1 }))
        {
            stale.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await stale.Content.ReadFromJsonAsync<JsonElement>(Cancellation)).GetProperty("current").GetProperty("name").GetString().ShouldBe("UX");
        }

        using (var deleted = await owner.DeleteProjectTagAsync(key, design))
        {
            deleted.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var again = await owner.DeleteProjectTagAsync(key, design))
        {
            again.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        (updated.GetProperty("name").GetString(), updated.GetProperty("version").GetInt32()).ShouldBe(("UX", 2));
        Names(await ReadAsync(await owner.GetProjectAsync(key))).ShouldBeEmpty();
        var actions = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == projectId && entry.Action.StartsWith("project.tag_"))
            .OrderBy(entry => entry.OccurredAt)
            .ThenBy(entry => entry.Id)
            .Select(entry => entry.Action)
            .ToListAsync(Cancellation));
        actions.ShouldBe(
        [
            ActivityActions.ProjectTagCreated,
            ActivityActions.ProjectTagRenamed,
            ActivityActions.ProjectTagRecolored,
            ActivityActions.ProjectTagDeleted,
        ]);
    }

    [Fact]
    public async Task Only_the_owner_manages_project_tags()
    {
        var owner = await OwnerAsync();
        var project = await owner.CreateProjectAsync($"Owned {Next()}");
        var key = project.GetProperty("key").GetString()!;
        var user = await app.CreateUserAsync($"ptag{Next()}");
        await app.AddMemberAsync(project.GetProperty("id").GetGuid(), user, ProjectRole.Admin.Id);
        using var admin = app.CreateBrowser();
        await admin.SignInAsync(user);

        using var refused = await admin.TryCreateProjectTagAsync(key, "Admin's");

        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static IEnumerable<string?> Names(JsonElement project) =>
        project.GetProperty("tags").EnumerateArray().Select(tag => tag.GetProperty("name").GetString());

    private static int Next() => Interlocked.Increment(ref _sequence);

    private static async Task<JsonElement> ReadAsync(HttpResponseMessage response)
    {
        using (response)
        {
            response.IsSuccessStatusCode.ShouldBeTrue(await response.Content.ReadAsStringAsync(Cancellation));
            return await response.Content.ReadFromJsonAsync<JsonElement>(Cancellation);
        }
    }

    private async Task<Browser> OwnerAsync()
    {
        var owner = app.CreateBrowser();
        await owner.SignInAsync(FloweApp.SuperAdmin);
        return owner;
    }
}
