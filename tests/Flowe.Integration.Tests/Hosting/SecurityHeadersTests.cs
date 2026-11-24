// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Hosting;

/// <summary>Architecture: Security, HTTP security headers.</summary>
public sealed class SecurityHeadersTests(FloweApp app) : IClassFixture<FloweApp>
{
    [Fact]
    public async Task Responses_carry_the_security_headers_and_the_content_security_policy()
    {
        using var client = app.CreateClient();

        using var response = await client.GetAsync(new Uri("/api/v1/system/status", UriKind.Relative), TestContext.Current.CancellationToken);

        Header(response, "Content-Security-Policy").ShouldBe(
            "default-src 'self'; script-src 'self'; "
            + "style-src 'self' 'unsafe-inline'; "
            + "img-src 'self' data: blob:; connect-src 'self'; "
            + "font-src 'self'; frame-ancestors 'none'; base-uri 'none'; form-action 'self'");
        Header(response, "X-Content-Type-Options").ShouldBe("nosniff");
        Header(response, "Referrer-Policy").ShouldBe("no-referrer");
        Header(response, "Cross-Origin-Opener-Policy").ShouldBe("same-origin");
        Header(response, "Permissions-Policy").ShouldContain("camera=()");
        response.Headers.Contains("Server").ShouldBeFalse();
    }

    [Fact]
    public async Task The_API_sends_no_CORS_headers_so_other_sites_cannot_read_it()
    {
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", "https://evil.example");

        using var response = await client.GetAsync(new Uri("/api/v1/system/status", UriKind.Relative), TestContext.Current.CancellationToken);

        response.Headers.Contains("Access-Control-Allow-Origin").ShouldBeFalse();
    }

    private static string Header(HttpResponseMessage response, string name) =>
        string.Join(", ", response.Headers.TryGetValues(name, out var values) ? values : []);
}
