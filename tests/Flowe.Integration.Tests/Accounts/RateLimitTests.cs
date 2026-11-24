// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Accounts;

/// <summary>ADR 0018: the endpoints that need no sign-in are limited per IP address.</summary>
public sealed class RateLimitTests(StrictRateLimitFloweApp app) : IClassFixture<StrictRateLimitFloweApp>
{
    [Fact]
    public async Task Sign_ins_beyond_the_limit_are_refused_with_a_retry_time()
    {
        using var browser = app.CreateBrowser();
        for (var attempt = 0; attempt < StrictRateLimitFloweApp.AnonymousRequestsPerMinute; attempt++)
        {
            using var allowed = await browser.TrySignInAsync("jana", "not the password at all");
            allowed.StatusCode.ShouldNotBe(HttpStatusCode.TooManyRequests);
        }

        using var refused = await browser.TrySignInAsync("jana", "not the password at all");

        refused.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);
        refused.Headers.RetryAfter.ShouldNotBeNull();
        (await refused.ReadErrorCodeAsync()).ShouldBe("rate_limit.exceeded");
    }
}
