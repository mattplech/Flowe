// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Accounts;

/// <summary>ADR 0010: requests that change something come from Flowe's own pages and carry the session's CSRF token.</summary>
public sealed class CsrfTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    private static readonly Uri Session = new("/api/v1/session", UriKind.Relative);
    private static readonly Uri SignIn = new("/api/v1/auth/sign-in", UriKind.Relative);

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task A_cookie_authenticated_change_without_the_CSRF_token_is_refused()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        browser.Http.DefaultRequestHeaders.Remove(Browser.CsrfHeader);

        using var response = await browser.Http.DeleteAsync(Session, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.ReadErrorCodeAsync()).ShouldBe("csrf.token_invalid");
    }

    [Fact]
    public async Task A_wrong_CSRF_token_is_refused()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        browser.Http.DefaultRequestHeaders.Remove(Browser.CsrfHeader);
        browser.Http.DefaultRequestHeaders.Add(Browser.CsrfHeader, "guessed");

        using var response = await browser.Http.DeleteAsync(Session, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Reading_needs_no_CSRF_token()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        browser.Http.DefaultRequestHeaders.Remove(Browser.CsrfHeader);

        using var response = await browser.Http.GetAsync(Session, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("http://flowe.test")]
    [InlineData("https://flowe.test.evil.example")]
    public async Task A_sign_in_from_another_origin_is_refused(string origin)
    {
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("Origin", origin);

        using var response = await client.PostAsJsonAsync(SignIn, Credentials(), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.ReadErrorCodeAsync()).ShouldBe("csrf.cross_origin");
    }

    [Fact]
    public async Task A_change_without_any_sign_of_its_origin_is_refused()
    {
        using var client = app.CreateClient();

        using var response = await client.PostAsJsonAsync(SignIn, Credentials(), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Sec_Fetch_Site_vouches_for_a_browser_that_omits_Origin()
    {
        using var client = app.CreateClient();
        client.DefaultRequestHeaders.Add("Sec-Fetch-Site", "same-origin");

        using var response = await client.PostAsJsonAsync(SignIn, Credentials(), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    private static object Credentials() => new { FloweApp.SuperAdmin.Username, FloweApp.SuperAdmin.Password };
}
