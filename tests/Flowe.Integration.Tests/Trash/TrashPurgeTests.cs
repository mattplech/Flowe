// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Trash;

/// <summary>
/// The hourly trash purge (architecture: Background jobs) deletes items permanently 30 days after
/// each was deleted, a column with every task in it, as the System actor (requirements §8.8). The
/// clock is fake.
/// </summary>
public sealed class TrashPurgeTests(FakeClockFloweApp app) : IClassFixture<FakeClockFloweApp>, IAsyncLifetime
{
    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Items_are_deleted_permanently_30_days_after_they_were_deleted()
    {
        using var owner = await SignedInAsync();
        var project = await owner.CreateProjectAsync("Old things");
        var key = project.GetProperty("key").GetString()!;
        var projectId = project.GetProperty("id").GetGuid();
        var toDo = (await owner.ReadBoardAsync(key)).GetProperty("columns")[0].GetProperty("id").GetGuid();
        var review = (await owner.AddColumnAsync(key)).GetProperty("id").GetGuid();
        var inReview = await TaskIdAsync(owner, key, review);
        var early = await TaskIdAsync(owner, key, toDo);
        var late = await TaskIdAsync(owner, key, toDo);
        var tag = await owner.CreateTagAsync(key, "Legacy");
        (await owner.DeleteColumnAsync(key, review)).EnsureSuccessStatusCode();
        (await owner.DeleteTaskAsync($"{key}-2")).EnsureSuccessStatusCode();
        (await owner.DeleteTagAsync(key, tag)).EnsureSuccessStatusCode();

        app.FakeClock.Advance(TimeSpan.FromDays(20));
        using var later = await SignedInAsync();
        (await later.DeleteTaskAsync($"{key}-3")).EnsureSuccessStatusCode();
        app.FakeClock.Advance(TimeSpan.FromDays(10) + TimeSpan.FromHours(1));

        await WaitUntilAsync(() => app.QueryAsAppAsync(db => db.Tasks.IgnoreQueryFilters().AnyAsync(task => task.Id == early, Cancellation)), false);
        (await app.QueryAsAppAsync(db => db.Tasks.IgnoreQueryFilters().AnyAsync(task => task.Id == inReview, Cancellation))).ShouldBeFalse();
        (await app.QueryAsAppAsync(db => db.Columns.IgnoreQueryFilters().AnyAsync(column => column.Id == review, Cancellation))).ShouldBeFalse();
        (await app.QueryAsAppAsync(db => db.Tags.IgnoreQueryFilters().AnyAsync(row => row.Id == tag, Cancellation))).ShouldBeFalse();
        (await app.QueryAsAppAsync(db => db.Tasks.IgnoreQueryFilters().AnyAsync(task => task.Id == late, Cancellation))).ShouldBeTrue();

        var entries = await app.QueryAsAppAsync(db => db.ActivityLog
            .Where(entry => entry.ProjectId == projectId && entry.Action.EndsWith(".purged"))
            .Select(entry => new { entry.Action, entry.ActorUserId, entry.ActorChannel })
            .ToListAsync(Cancellation));
        entries.Select(entry => entry.Action).Order().ShouldBe(["column.purged", "tag.purged", "task.purged"]);
        entries.ShouldAllBe(entry => entry.ActorUserId == null && entry.ActorChannel == AccessChannel.System);
    }

    private async Task<Browser> SignedInAsync()
    {
        var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        return browser;
    }

    private static async Task<Guid> TaskIdAsync(Browser owner, string key, Guid column) =>
        (await owner.CreateTaskAsync(key, column, "Old")).GetProperty("id").GetGuid();

    private static async Task WaitUntilAsync(Func<Task<bool>> read, bool expected)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (await read() == expected)
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), Cancellation);
        }

        throw new TimeoutException("The condition didn't come true within 10 seconds.");
    }
}
