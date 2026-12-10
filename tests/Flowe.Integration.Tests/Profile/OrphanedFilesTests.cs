// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Profile;

/// <summary>
/// The daily orphaned files job (architecture: Background jobs) deletes files that no record refers
/// to once they are a day old, and leaves recorded ones alone. The clock is fake.
/// </summary>
public sealed class OrphanedFilesTests(FakeClockFloweApp app) : IClassFixture<FakeClockFloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Files_without_a_record_go_after_a_day_and_avatars_stay()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        var (fileId, thumbnailId) = await browser.SetAvatarAsync();
        var directory = Path.Combine(app.FilesDirectory, "avatar");
        var orphan = Path.Combine(directory, Guid.NewGuid().ToString("D"));
        var halfWritten = Path.Combine(directory, Guid.NewGuid().ToString("D") + ".partial");
        await File.WriteAllBytesAsync(orphan, [1, 2, 3], TestContext.Current.CancellationToken);
        await File.WriteAllBytesAsync(halfWritten, [4, 5], TestContext.Current.CancellationToken);

        // The job ran at startup; its next run is a day later, when the orphans are older than a day.
        app.FakeClock.Advance(TimeSpan.FromDays(1) + TimeSpan.FromHours(1));

        await WaitUntilAsync(() => !File.Exists(orphan) && !File.Exists(halfWritten));
        File.Exists(Path.Combine(directory, fileId.ToString("D"))).ShouldBeTrue();
        File.Exists(Path.Combine(directory, thumbnailId.ToString("D"))).ShouldBeTrue();
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (condition())
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The condition didn't come true within 10 seconds.");
    }
}
