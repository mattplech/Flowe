// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Setup;

/// <summary>Architecture: Setup. Two setups at the same moment can't both succeed.</summary>
public sealed class ConcurrentSetupTests(FloweApp app) : IClassFixture<FloweApp>
{
    [Fact]
    public async Task Of_two_simultaneous_setups_exactly_one_succeeds()
    {
        var setupCode = app.EnterSetupMode();
        using var first = app.CreateBrowser();
        using var second = app.CreateBrowser();

        var responses = await Task.WhenAll(
            first.CompleteSetupAsync(setupCode, FloweApp.SuperAdmin),
            second.CompleteSetupAsync(setupCode, FloweApp.SuperAdmin with { Username = "petr" }));

        responses.Select(response => response.StatusCode).Order()
            .ShouldBe([HttpStatusCode.NoContent, HttpStatusCode.Conflict]);
        (await app.QueryAsAppAsync(db => db.Users.CountAsync(TestContext.Current.CancellationToken))).ShouldBe(1);
        foreach (var response in responses)
        {
            response.Dispose();
        }
    }
}
