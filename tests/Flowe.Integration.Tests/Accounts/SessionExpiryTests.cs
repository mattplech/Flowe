// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Accounts;

/// <summary>
/// Sessions end 30 days after sign-in (requirements §6.4), and the hourly credential cleanup job
/// deletes them (architecture: Background jobs). The clock is fake, so no test waits for real time.
/// </summary>
public sealed class SessionExpiryTests(FakeClockFloweApp app) : IClassFixture<FakeClockFloweApp>, IAsyncLifetime
{
    private static readonly Uri Session = new("/api/v1/session", UriKind.Relative);

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_session_ends_30_days_after_sign_in_and_the_cleanup_job_deletes_it()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        (await CountSessionsAsync()).ShouldBe(1);

        app.FakeClock.Advance(TimeSpan.FromDays(30));
        using var afterExpiry = await browser.Http.GetAsync(Session, TestContext.Current.CancellationToken);

        afterExpiry.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);

        // The scheduler runs the job again once its hourly interval has passed.
        app.FakeClock.Advance(TimeSpan.FromHours(1));
        await WaitUntilAsync(async () => await CountSessionsAsync() == 0);
    }

    private Task<int> CountSessionsAsync() =>
        app.QueryAsAppAsync(db => db.Sessions.CountAsync(TestContext.Current.CancellationToken));

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The condition didn't come true within 10 seconds.");
    }
}
