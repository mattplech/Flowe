// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Tasks;

/// <summary>Requirements §14.5: a project holds at most the configured number of tasks; numbers aren't used up by refusals.</summary>
public sealed class TaskLimitTests(StrictTaskLimitsFloweApp app) : IClassFixture<StrictTaskLimitsFloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Creating_a_task_beyond_the_limit_is_refused()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        await browser.CreateProjectAsync("Small Project", "SMALL");
        var toDo = (await browser.ReadBoardAsync("SMALL")).GetProperty("columns")[0].GetProperty("id").GetGuid();
        for (var count = 0; count < StrictTaskLimitsFloweApp.MaxTasks; count++)
        {
            await browser.CreateTaskAsync("SMALL", toDo, "Task");
        }

        using var refused = await browser.TryCreateTaskAsync("SMALL", new { columnId = toDo, title = "One too many" });
        (await browser.DeleteTaskAsync("SMALL-1")).EnsureSuccessStatusCode();
        using var refusedWithTrash = await browser.TryCreateTaskAsync("SMALL", new { columnId = toDo, title = "Still one too many" });
        (await browser.PurgeTaskAsync("SMALL-1")).EnsureSuccessStatusCode();
        var next = await browser.CreateTaskAsync("SMALL", toDo, "After deleting one permanently");

        refused.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await refused.ReadErrorCodeAsync()).ShouldBe("project.task_limit_reached");

        // Tasks in the trash count toward the limit (requirements §5.5).
        (await refusedWithTrash.ReadErrorCodeAsync()).ShouldBe("project.task_limit_reached");
        next.GetProperty("key").GetString().ShouldBe("SMALL-3");
    }
}
