// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Projects;

/// <summary>Requirements §7.1 and §13.8: creating projects, their keys, and the list on the home page.</summary>
public sealed class ProjectTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Creating_a_project_makes_the_user_its_Owner_with_three_columns()
    {
        using var browser = await SignedInBrowserAsync();

        var created = await browser.CreateProjectAsync("Marketing Website", color: "rose");

        created.GetProperty("key").GetString().ShouldBe("MW");
        created.GetProperty("name").GetString().ShouldBe("Marketing Website");
        created.GetProperty("color").GetString().ShouldBe("rose");
        created.GetProperty("owner").GetProperty("username").GetString().ShouldBe("jana");
        created.GetProperty("taskCount").GetInt32().ShouldBe(0);

        var projectId = created.GetProperty("id").GetGuid();
        var columns = await app.QueryAsAppAsync(db => db.Columns
            .Where(column => column.ProjectId == projectId)
            .OrderBy(column => column.OrderKey)
            .ToListAsync(Cancellation));
        columns.Select(column => column.Name.Value).ShouldBe(["To Do", "In Progress", "Done"]);
        columns.Select(column => column.IsDone).ShouldBe([false, false, true]);

        var owner = await app.QueryAsAppAsync(db => db.Projects
            .AsNoTracking()
            .Where(project => project.Id == projectId)
            .SelectMany(project => project.Members)
            .SingleAsync(Cancellation));
        owner.RoleId.ShouldBe(ProjectRole.Owner.Id);
    }

    [Fact]
    public async Task Creating_a_project_is_recorded_and_sets_its_last_change()
    {
        using var browser = await SignedInBrowserAsync();

        var created = await browser.CreateProjectAsync("Recorded Project");

        var projectId = created.GetProperty("id").GetGuid();
        var entry = await app.QueryAsAppAsync(db => db.ActivityLog.SingleAsync(entry => entry.ProjectId == projectId, Cancellation));
        entry.Action.ShouldBe(ActivityActions.ProjectCreated);
        entry.TargetLabel.ShouldBe("Recorded Project");

        // Shown in the user's time zone, with its offset (ADR 0021).
        var lastChangedAt = created.GetProperty("lastChangedAt").GetDateTimeOffset();
        lastChangedAt.ShouldBe(entry.OccurredAt, TimeSpan.FromMilliseconds(1));
        lastChangedAt.Offset.ShouldBe(TimeZoneInfo.FindSystemTimeZoneById("Europe/Prague").GetUtcOffset(lastChangedAt));
    }

    [Fact]
    public async Task The_list_holds_the_users_projects_most_recently_changed_first()
    {
        using var browser = await SignedInBrowserAsync();
        await browser.CreateProjectAsync("Listed First");
        await browser.CreateProjectAsync("Listed Second");

        var projects = await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects", Cancellation);

        var names = projects.EnumerateArray().Select(project => project.GetProperty("name").GetString()).ToList();
        names.IndexOf("Listed Second").ShouldBeLessThan(names.IndexOf("Listed First"));
    }

    [Fact]
    public async Task A_generated_key_takes_the_next_free_one()
    {
        using var browser = await SignedInBrowserAsync();

        var first = await browser.CreateProjectAsync("Website");
        var second = await browser.CreateProjectAsync("Website");

        first.GetProperty("key").GetString().ShouldBe("WEB");
        second.GetProperty("key").GetString().ShouldBe("WEB1");
    }

    [Fact]
    public async Task A_typed_key_that_is_taken_is_refused_without_saying_by_what()
    {
        using var browser = await SignedInBrowserAsync();
        await browser.CreateProjectAsync("Design System", key: "DS");

        using var response = await browser.TryCreateProjectAsync("Data Science", key: "ds");

        response.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        var problem = await response.ReadProblemAsync();
        problem.GetProperty("code").GetString().ShouldBe("project.key_unavailable");
        problem.GetProperty("title").GetString().ShouldBe("This key isn't available.");
    }

    [Fact]
    public async Task A_key_check_says_whether_a_key_is_free_or_suggests_one_from_a_name()
    {
        using var browser = await SignedInBrowserAsync();
        await browser.CreateProjectAsync("Checked Keys", key: "CK");

        var taken = await CheckAsync(browser, "?key=ck");
        var free = await CheckAsync(browser, "?key=CK2");
        var suggested = await CheckAsync(browser, "?name=Checked%20Keys");

        (taken.GetProperty("key").GetString(), taken.GetProperty("available").GetBoolean()).ShouldBe(("CK", false));
        (free.GetProperty("key").GetString(), free.GetProperty("available").GetBoolean()).ShouldBe(("CK2", true));
        (suggested.GetProperty("key").GetString(), suggested.GetProperty("available").GetBoolean()).ShouldBe(("CK1", true));
    }

    [Fact]
    public async Task Every_invalid_field_is_reported()
    {
        using var browser = await SignedInBrowserAsync();

        using var response = await browser.TryCreateProjectAsync("", key: "1");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.ReadProblemAsync()).GetProperty("errors");
        errors.GetProperty("name")[0].GetProperty("code").GetString().ShouldBe("required");
        errors.GetProperty("key")[0].GetProperty("code").GetString().ShouldBe("too_short");
    }

    [Fact]
    public async Task Projects_need_a_signed_in_user()
    {
        using var browser = app.CreateBrowser();

        using var response = await browser.Http.GetAsync("/api/v1/projects", Cancellation);

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    private static async Task<JsonElement> CheckAsync(Browser browser, string query) =>
        await browser.Http.GetFromJsonAsync<JsonElement>($"/api/v1/project-keys/availability{query}", Cancellation);

    private async Task<Browser> SignedInBrowserAsync()
    {
        var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        return browser;
    }
}
