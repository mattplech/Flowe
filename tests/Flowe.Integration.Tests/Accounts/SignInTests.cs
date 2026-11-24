// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Accounts;

/// <summary>Requirements §6.4 and ADR 0010: sign-in, the session cookie, and sign-out.</summary>
public sealed class SignInTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Signing_in_sets_a_host_only_secure_session_cookie()
    {
        using var browser = app.CreateBrowser();

        using var response = await browser.TrySignInAsync("jana", FloweApp.SuperAdmin.Password);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var cookie = response.Headers.GetValues("Set-Cookie").Single();
        cookie.ShouldStartWith("__Host-flowe_session=");
        cookie.ShouldContain("path=/", Case.Insensitive);
        cookie.ShouldContain("secure", Case.Insensitive);
        cookie.ShouldContain("samesite=lax", Case.Insensitive);
        cookie.ShouldContain("httponly", Case.Insensitive);
        cookie.ShouldNotContain("domain=", Case.Insensitive);
    }

    [Fact]
    public async Task The_session_gives_the_user_and_a_CSRF_token()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);

        var session = await browser.GetSessionAsync();

        session.GetProperty("user").GetProperty("username").GetString().ShouldBe("jana");
        session.GetProperty("csrfToken").GetString().ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Usernames_are_case_insensitive()
    {
        using var browser = app.CreateBrowser();

        using var response = await browser.TrySignInAsync("JANA", FloweApp.SuperAdmin.Password);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task A_wrong_password_and_an_unknown_username_give_the_same_answer()
    {
        using var browser = app.CreateBrowser();

        using var wrongPassword = await browser.TrySignInAsync("jana", "not the password at all");
        using var unknownUser = await browser.TrySignInAsync("nobody", FloweApp.SuperAdmin.Password);

        wrongPassword.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        unknownUser.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        WithoutTraceId(await wrongPassword.ReadProblemAsync()).ShouldBe(WithoutTraceId(await unknownUser.ReadProblemAsync()));
        wrongPassword.Headers.Contains("Set-Cookie").ShouldBeFalse();
    }

    [Fact]
    public async Task Successful_and_failed_sign_ins_are_audited()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);
        using var failed = await browser.TrySignInAsync("mallory", "not the password at all");

        var entries = await app.QueryAsAppAsync(db => db.AuditLog
            .Where(entry => entry.Action == AuditActions.SignedIn || entry.TargetUsername == "mallory")
            .ToListAsync(TestContext.Current.CancellationToken));

        entries.ShouldContain(entry => entry.Action == AuditActions.SignedIn && entry.TargetUsername == "jana" && entry.TargetRank == 3);
        entries.ShouldContain(entry => entry.Action == AuditActions.SignInFailed && entry.TargetUserId == null && entry.TargetRank == null);
    }

    [Fact]
    public async Task Signing_out_ends_the_session_and_removes_the_cookie()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);

        using var signOut = await browser.Http.DeleteAsync(new Uri("/api/v1/session", UriKind.Relative), TestContext.Current.CancellationToken);
        using var afterwards = await browser.Http.GetAsync(new Uri("/api/v1/session", UriKind.Relative), TestContext.Current.CancellationToken);

        signOut.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        signOut.Headers.GetValues("Set-Cookie").Single().ShouldContain("expires=Thu, 01 Jan 1970", Case.Insensitive);
        afterwards.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
        (await afterwards.ReadErrorCodeAsync()).ShouldBe("auth.unauthenticated");
    }

    [Fact]
    public async Task A_signed_out_session_stays_signed_out_when_its_cookie_is_replayed()
    {
        using var browser = app.CreateBrowser();
        var sessionCookie = await browser.SignInAsync(FloweApp.SuperAdmin);
        using var copy = app.CreateClient(handleCookies: false);
        copy.DefaultRequestHeaders.Add("Cookie", sessionCookie);

        using var beforeSignOut = await copy.GetAsync(new Uri("/api/v1/session", UriKind.Relative), TestContext.Current.CancellationToken);
        using var signOut = await browser.Http.DeleteAsync(new Uri("/api/v1/session", UriKind.Relative), TestContext.Current.CancellationToken);
        using var afterSignOut = await copy.GetAsync(new Uri("/api/v1/session", UriKind.Relative), TestContext.Current.CancellationToken);

        beforeSignOut.StatusCode.ShouldBe(HttpStatusCode.OK);
        afterSignOut.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task API_responses_are_never_cached()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);

        using var response = await browser.Http.GetAsync(new Uri("/api/v1/session", UriKind.Relative), TestContext.Current.CancellationToken);

        response.Headers.CacheControl?.NoStore.ShouldBeTrue();
    }

    private static Dictionary<string, string> WithoutTraceId(JsonElement problem) =>
        problem.EnumerateObject()
            .Where(property => property.Name != "traceId")
            .ToDictionary(property => property.Name, property => property.Value.ToString());
}
