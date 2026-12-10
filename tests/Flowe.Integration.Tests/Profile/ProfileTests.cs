// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Profile;

/// <summary>Requirements §6.1 and §13.3: the display name, and regional settings kept on the server.</summary>
public sealed class ProfileTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_session_carries_the_users_preferences_and_no_avatar_at_first()
    {
        using var browser = await SignedInAsNewUserAsync("prefs");

        var user = (await browser.GetSessionAsync()).GetProperty("user");

        user.GetProperty("avatar").ValueKind.ShouldBe(JsonValueKind.Null);
        var preferences = user.GetProperty("preferences");
        preferences.TryGetProperty("theme", out _).ShouldBeFalse();
        preferences.GetProperty("timeZone").GetString().ShouldBe("Europe/Prague");
        preferences.GetProperty("dateFormat").GetString().ShouldBe("monthNameDayYear");
        preferences.GetProperty("timeFormat").GetString().ShouldBe("twentyFourHour");
        preferences.GetProperty("firstDayOfWeek").GetString().ShouldBe("monday");
    }

    [Fact]
    public async Task The_display_name_changes_and_the_session_shows_it()
    {
        using var browser = await SignedInAsNewUserAsync("renamed");

        using var response = await browser.UpdateProfileAsync("  Renée Müller ");

        var user = await AuthorizationMatrixApp.ReadJsonAsync(response, HttpStatusCode.OK);
        user.GetProperty("displayName").GetString().ShouldBe("Renée Müller");
        user.GetProperty("username").GetString().ShouldBe("renamed");
        (await browser.GetSessionAsync()).GetProperty("user").GetProperty("displayName").GetString().ShouldBe("Renée Müller");
    }

    [Fact]
    public async Task An_empty_display_name_is_refused_on_its_field()
    {
        using var browser = await SignedInAsNewUserAsync("blank");

        using var response = await browser.UpdateProfileAsync("   ");

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).GetProperty("errors").TryGetProperty("displayName", out _).ShouldBeTrue();
    }

    [Fact]
    public async Task Preferences_left_out_stay_and_the_others_change()
    {
        using var browser = await SignedInAsNewUserAsync("partial");

        using var response = await browser.UpdatePreferencesAsync(new { timeFormat = "twelveHour", firstDayOfWeek = "sunday" });

        var preferences = (await AuthorizationMatrixApp.ReadJsonAsync(response, HttpStatusCode.OK)).GetProperty("preferences");
        preferences.GetProperty("timeFormat").GetString().ShouldBe("twelveHour");
        preferences.GetProperty("firstDayOfWeek").GetString().ShouldBe("sunday");
        preferences.GetProperty("timeZone").GetString().ShouldBe("Europe/Prague");
        preferences.GetProperty("dateFormat").GetString().ShouldBe("monthNameDayYear");
    }

    [Fact]
    public async Task A_new_time_zone_changes_the_offset_of_the_times_the_API_writes()
    {
        using var browser = await SignedInAsNewUserAsync("traveller");
        await browser.CreateProjectAsync("Trip planning", "TRIP");

        (await LastChangeOffsetAsync(browser)).ShouldBe("+01:00");
        using var response = await browser.UpdatePreferencesAsync(new { timeZone = "Asia/Tokyo" });
        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        (await LastChangeOffsetAsync(browser)).ShouldBe("+09:00");
    }

    [Theory]
    [InlineData("""{ "timeZone": "Mars/Olympus_Mons" }""", "timeZone")]
    [InlineData("""{ "timeFormat": "decimal" }""", null)]
    [InlineData("""{ "dateFormat": 3 }""", null)]
    [InlineData("""{ "firstDayOfWeek": "saturday" }""", null)]
    public async Task Unknown_values_are_refused(string body, string? field)
    {
        using var browser = await SignedInAsNewUserAsync($"odd{Math.Abs(body.GetHashCode(StringComparison.Ordinal))}");

        using var content = new StringContent(body, System.Text.Encoding.UTF8, "application/json");
        using var response = await browser.Http.PatchAsync("/api/v1/me/preferences", content, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        if (field is not null)
        {
            (await response.ReadProblemAsync()).GetProperty("errors").TryGetProperty(field, out _).ShouldBeTrue();
        }
    }

    private async Task<Browser> SignedInAsNewUserAsync(string username)
    {
        var user = await app.CreateUserAsync(username);
        var browser = app.CreateBrowser();
        await browser.SignInAsync(user);
        return browser;
    }

    private static async Task<string> LastChangeOffsetAsync(Browser browser)
    {
        var projects = await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/projects", TestContext.Current.CancellationToken);
        var lastChangedAt = projects.EnumerateArray().Single().GetProperty("lastChangedAt").GetString()!;
        return lastChangedAt[^6..];
    }
}
