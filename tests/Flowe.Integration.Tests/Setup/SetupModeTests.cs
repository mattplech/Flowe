// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Setup;

/// <summary>Requirements §6.2: until setup is complete, the app does nothing but setup. These tests never complete it.</summary>
public sealed class SetupModeTests(FloweApp app) : IClassFixture<FloweApp>
{
    [Fact]
    public async Task The_status_says_setup_is_required_where_the_source_code_is_and_how_strong_passwords_must_be()
    {
        using var browser = app.CreateBrowser();

        var status = await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/system/status", TestContext.Current.CancellationToken);

        status.GetProperty("setupRequired").GetBoolean().ShouldBeTrue();
        status.GetProperty("sourceCodeUrl").GetString().ShouldStartWith("https://github.com/mattplech/Flowe/tree/");
        status.GetProperty("passwordMinStrength").GetInt32().ShouldBe(3);
        status.GetProperty("version").GetString().ShouldNotBeNull().ShouldMatch(@"^\d+\.\d+\.\d+");
        status.GetProperty("changelogUrl").GetString().ShouldBe($"{status.GetProperty("sourceCodeUrl").GetString()}/CHANGELOG.md");
        status.GetProperty("documentationUrl").GetString().ShouldBe($"{status.GetProperty("sourceCodeUrl").GetString()}/docs");
        status.GetProperty("demo").GetBoolean().ShouldBeFalse();
    }

    [Fact]
    public async Task Every_other_endpoint_answers_setup_required()
    {
        using var browser = app.CreateBrowser();

        using var session = await browser.Http.GetAsync(new Uri("/api/v1/session", UriKind.Relative), TestContext.Current.CancellationToken);
        using var signIn = await browser.TrySignInAsync("jana", "correct horse battery staple");

        session.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await session.ReadErrorCodeAsync()).ShouldBe("setup.required");
        signIn.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await signIn.ReadErrorCodeAsync()).ShouldBe("setup.required");
    }

    [Fact]
    public async Task A_wrong_setup_code_is_reported_on_its_field()
    {
        app.EnterSetupMode();
        using var browser = app.CreateBrowser();

        using var response = await browser.CompleteSetupAsync("AAAA-AAAA-AAAA", FloweApp.SuperAdmin);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.ReadProblemAsync();
        problem.GetProperty("code").GetString().ShouldBe("validation.failed");
        problem.GetProperty("errors").GetProperty("setupCode")[0].GetProperty("code").GetString().ShouldBe("wrong_setup_code");
    }

    [Fact]
    public async Task Every_invalid_field_is_reported_at_once()
    {
        using var browser = app.CreateBrowser();

        using var response = await browser.CompleteSetupAsync(app.EnterSetupMode(), new TestUser("j", "", "jana-short"));

        var errors = (await response.ReadProblemAsync()).GetProperty("errors");
        errors.GetProperty("username")[0].GetProperty("code").GetString().ShouldBe("too_short");
        errors.GetProperty("displayName")[0].GetProperty("code").GetString().ShouldBe("required");
        errors.GetProperty("password")[0].GetProperty("code").GetString().ShouldBe("too_short");
    }

    [Fact]
    public async Task A_password_that_is_easy_to_guess_is_refused()
    {
        using var browser = app.CreateBrowser();

        using var response = await browser.CompleteSetupAsync(app.EnterSetupMode(), FloweApp.SuperAdmin with { Password = "testpassword123" });

        var errors = (await response.ReadProblemAsync()).GetProperty("errors");
        errors.GetProperty("password")[0].GetProperty("code").GetString().ShouldBe("too_weak");
    }

    [Fact]
    public async Task A_password_made_of_the_display_name_is_refused()
    {
        using var browser = app.CreateBrowser();

        // Strong on its own, but "Nováková" is part of the display name "Jana Nováková".
        using var response = await browser.CompleteSetupAsync(app.EnterSetupMode(), FloweApp.SuperAdmin with { Password = "nováková2026" });

        var errors = (await response.ReadProblemAsync()).GetProperty("errors");
        errors.GetProperty("password")[0].GetProperty("code").GetString().ShouldBe("too_weak");
    }
}
