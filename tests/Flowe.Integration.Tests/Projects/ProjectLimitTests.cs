// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Projects;

/// <summary>Requirements §7.1 and architecture, Rate limiting: the project limit, also for ownership transfers, and the limit on key checks.</summary>
public sealed class ProjectLimitTests(StrictProjectLimitsFloweApp app) : IClassFixture<StrictProjectLimitsFloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Creating_more_projects_than_a_user_may_own_is_refused()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);

        // Created at once, so the limit must hold against requests that run side by side.
        var attempts = await Task.WhenAll(Enumerable.Range(1, StrictProjectLimitsFloweApp.MaxOwnedProjects + 2)
            .Select(number => browser.TryCreateProjectAsync($"Project {number}")));

        attempts.Count(response => response.StatusCode == HttpStatusCode.Created).ShouldBe(StrictProjectLimitsFloweApp.MaxOwnedProjects);
        var refused = attempts.Where(response => response.StatusCode != HttpStatusCode.Created).ToList();
        refused.ShouldAllBe(response => response.StatusCode == HttpStatusCode.Conflict);
        (await refused[0].ReadErrorCodeAsync()).ShouldBe("project.limit_reached");
        foreach (var response in attempts)
        {
            response.Dispose();
        }
    }

    [Fact]
    public async Task Ownership_is_not_transferred_to_a_member_who_owns_the_most_projects_allowed()
    {
        var giver = await app.CreateUserAsync("giver");
        var taker = await app.CreateUserAsync("taker");
        using var giverBrowser = app.CreateBrowser();
        await giverBrowser.SignInAsync(giver);
        using var takerBrowser = app.CreateBrowser();
        await takerBrowser.SignInAsync(taker);
        for (var number = 0; number < StrictProjectLimitsFloweApp.MaxOwnedProjects; number++)
        {
            await takerBrowser.CreateProjectAsync($"Taken {number}");
        }

        var project = await giverBrowser.CreateProjectAsync("Given");
        var key = project.GetProperty("key").GetString()!;
        await app.AddMemberAsync(project.GetProperty("id").GetGuid(), taker, Flowe.Domain.Projects.ProjectRole.Admin.Id);

        using var refused = await giverBrowser.TransferOwnershipAsync(key, await app.UserIdAsync(taker.Username));

        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await refused.ReadErrorCodeAsync()).ShouldBe("project.limit_reached");
    }

    [Fact]
    public async Task Key_checks_beyond_the_limit_are_refused()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        for (var check = 0; check < StrictProjectLimitsFloweApp.KeyChecksPerMinute; check++)
        {
            using var allowed = await browser.Http.GetAsync("/api/v1/project-keys/availability?key=ABC", TestContext.Current.CancellationToken);
            allowed.StatusCode.ShouldBe(HttpStatusCode.OK);
        }

        using var refused = await browser.Http.GetAsync("/api/v1/project-keys/availability?name=Anything", TestContext.Current.CancellationToken);

        refused.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        refused.Headers.RetryAfter.ShouldNotBeNull();
    }
}
