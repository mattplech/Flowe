// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using Flowe.Integration.Tests.TestHost;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Flowe.Integration.Tests.Hosting;

/// <summary>
/// Architecture: Deployment and operations. When the public URL is HTTPS, plain HTTP is redirected
/// to the same address at the public URL with 308, before any page loads or any request is handled.
/// </summary>
public sealed class HttpsRedirectTests(FloweApp app, PostgresServer postgres) : IClassFixture<FloweApp>
{
    private static readonly Uri PlainHttp = new("http://flowe.test");

    [Fact]
    public async Task Plain_HTTP_is_redirected_to_the_same_path_and_query_at_the_public_URL()
    {
        using var client = app.CreateClient(address: PlainHttp);

        using var response = await client.GetAsync(new Uri("/p/FLOWE?view=board", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.PermanentRedirect);
        Location(response).ShouldBe("https://flowe.test/p/FLOWE?view=board");
    }

    [Fact]
    public async Task A_sign_in_over_plain_HTTP_is_redirected_before_it_is_handled()
    {
        using var client = app.CreateClient(address: PlainHttp);

        using var response = await client.PostAsJsonAsync(
            "/api/v1/auth/sign-in", new { username = "jana", password = "sent in the clear" }, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.PermanentRedirect);
        Location(response).ShouldBe("https://flowe.test/api/v1/auth/sign-in");
    }

    [Fact]
    public async Task Nothing_is_redirected_while_the_public_URL_is_plain_HTTP()
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()))
        {
            ["FLOWE_PUBLIC_BASE_URL"] = PlainHttp.ToString(),
        };
        await using var factory = new FloweAppFactory(settings);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = PlainHttp, AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/api/v1/system/status", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Headers.Contains("Strict-Transport-Security").ShouldBeFalse();
    }

    [Fact]
    public async Task A_public_URL_with_a_port_keeps_it_in_the_redirect()
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()))
        {
            ["FLOWE_PUBLIC_BASE_URL"] = "https://flowe.test:8443",
        };
        await using var factory = new FloweAppFactory(settings);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions { BaseAddress = PlainHttp, AllowAutoRedirect = false });

        using var response = await client.GetAsync(new Uri("/", UriKind.Relative), TestContext.Current.CancellationToken);

        Location(response).ShouldBe("https://flowe.test:8443/");
    }

    /// <summary>As sent: <see cref="Uri"/> equality would hide a default port such as <c>:443</c>.</summary>
    private static string? Location(HttpResponseMessage response) => response.Headers.Location?.OriginalString;
}
