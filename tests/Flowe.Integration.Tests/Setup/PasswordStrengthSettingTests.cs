// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Integration.Tests.TestHost;
using Microsoft.Extensions.Options;

namespace Flowe.Integration.Tests.Setup;

/// <summary><c>FLOWE_PASSWORD_MIN_STRENGTH</c> sets the zxcvbn score a new password needs (ADR 0036).</summary>
public sealed class PasswordStrengthSettingTests(StrictPasswordFloweApp app, PostgresServer postgres) : IClassFixture<StrictPasswordFloweApp>
{
    [Fact]
    public async Task The_status_tells_the_web_app_the_configured_threshold()
    {
        using var browser = app.CreateBrowser();

        var status = await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/system/status", TestContext.Current.CancellationToken);

        status.GetProperty("passwordMinStrength").GetInt32().ShouldBe(4);
    }

    [Fact]
    public async Task A_password_below_the_configured_threshold_is_refused()
    {
        using var browser = app.CreateBrowser();

        // zxcvbn scores it 3: enough by default, not with the threshold at 4.
        using var response = await browser.CompleteSetupAsync(app.EnterSetupMode(), FloweApp.SuperAdmin with { Password = "floweboard12" });

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var errors = (await response.ReadProblemAsync()).GetProperty("errors");
        errors.GetProperty("password")[0].GetProperty("code").GetString().ShouldBe("too_weak");
    }

    [Theory]
    [InlineData("1")]
    [InlineData("5")]
    public async Task A_threshold_outside_2_to_4_stops_the_app_at_startup(string threshold)
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()))
        {
            ["FLOWE_PASSWORD_MIN_STRENGTH"] = threshold,
        };
        await using var factory = new FloweAppFactory(settings);

        var exception = Should.Throw<OptionsValidationException>(factory.StartServer);

        exception.Message.ShouldContain("FLOWE_PASSWORD_MIN_STRENGTH");
    }
}
