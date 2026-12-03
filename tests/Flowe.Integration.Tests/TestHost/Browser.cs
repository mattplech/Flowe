// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net.Http.Json;
using System.Text.Json;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// Talks to the API the way the web app does: from its own origin, with the session cookie, and
/// with the session's CSRF token once signed in.
/// </summary>
public sealed class Browser : IDisposable
{
    public const string CsrfHeader = "X-CSRF-Token";

    public Browser(HttpClient http)
    {
        Http = http;
        Http.DefaultRequestHeaders.Add("Origin", "https://flowe.test");
    }

    public HttpClient Http { get; }

    public Task<HttpResponseMessage> CompleteSetupAsync(string setupCode, TestUser user) =>
        Http.PostAsJsonAsync(
            "/api/v1/setup",
            new { setupCode, user.Username, user.DisplayName, user.Password, timeZone = "Europe/Prague" },
            TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> TrySignInAsync(string username, string password) =>
        Http.PostAsJsonAsync("/api/v1/auth/sign-in", new { username, password }, TestContext.Current.CancellationToken);

    /// <summary>Signs in and keeps the CSRF token for later requests, as the web app does.</summary>
    /// <returns>The session cookie, as a <c>Cookie</c> header would carry it.</returns>
    public async Task<string> SignInAsync(TestUser user)
    {
        using var response = await TrySignInAsync(user.Username, user.Password);
        response.EnsureSuccessStatusCode();
        var session = await GetSessionAsync();
        Http.DefaultRequestHeaders.Remove(CsrfHeader);
        Http.DefaultRequestHeaders.Add(CsrfHeader, session.GetProperty("csrfToken").GetString());
        return response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
    }

    public Task<HttpResponseMessage> TryCreateProjectAsync(string name, string? key = null, string color = "teal", string? description = null) =>
        Http.PostAsJsonAsync("/api/v1/projects", new { name, key, description, color }, TestContext.Current.CancellationToken);

    /// <summary>Creates a project and returns it as the API describes it.</summary>
    public async Task<JsonElement> CreateProjectAsync(string name, string? key = null, string color = "teal")
    {
        using var response = await TryCreateProjectAsync(name, key, color);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    public async Task<JsonElement> GetSessionAsync() =>
        await Http.GetFromJsonAsync<JsonElement>("/api/v1/session", TestContext.Current.CancellationToken);

    public void Dispose() => Http.Dispose();
}
