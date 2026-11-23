// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Health;

public sealed class HealthEndpointTests(FloweApp app) : IClassFixture<FloweApp>
{
    private static readonly Uri Health = new("/health", UriKind.Relative);

    [Fact]
    public async Task Answers_200_with_no_body_once_the_database_is_migrated()
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync(Health, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBeEmpty();
    }
}
