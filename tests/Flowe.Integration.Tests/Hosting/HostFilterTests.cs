// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Hosting;

/// <summary>ADR 0040: requests for any host name but the public URL's get a bare 400, except <c>/health</c>.</summary>
public sealed class HostFilterTests(FloweApp app) : IClassFixture<FloweApp>
{
    private static readonly Uri Status = new("/api/v1/system/status", UriKind.Relative);

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("https://flowe.test.evil.example")]
    [InlineData("https://203.0.113.1")]
    [InlineData("http://localhost:8080")]
    public async Task Requests_for_another_host_name_are_refused_with_a_bare_400(string address)
    {
        using var client = app.CreateClient(address: new Uri(address));

        using var response = await client.GetAsync(Status, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).ShouldBeEmpty();
    }

    [Theory]
    [InlineData("https://flowe.test")]
    [InlineData("https://flowe.test:8443")]
    public async Task The_public_host_name_is_accepted_on_any_port(string address)
    {
        using var client = app.CreateClient(address: new Uri(address));

        using var response = await client.GetAsync(Status, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Health_answers_where_Compose_s_health_check_asks_under_localhost_over_plain_HTTP()
    {
        using var client = app.CreateClient(address: new Uri("http://localhost:8080"));

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }
}
