// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Integration.Tests.TestHost;
using Flowe.Web.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flowe.Integration.Tests.Registration;

/// <summary>
/// Requirements §6.3: <c>FLOWE_REGISTRATION</c> makes registration invite-only (the default) or
/// open, and open registration is announced at startup (architecture: Startup checks).
/// </summary>
public sealed class RegistrationModeTests(OpenRegistrationFloweApp app, PostgresServer postgres)
    : IClassFixture<OpenRegistrationFloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_status_tells_the_web_app_that_registration_is_open()
    {
        using var browser = app.CreateBrowser();

        var status = await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/system/status", TestContext.Current.CancellationToken);

        status.GetProperty("registration").GetString().ShouldBe("open");
    }

    [Fact]
    public async Task Anyone_may_register_while_registration_is_open()
    {
        using var visitor = app.CreateBrowser();
        var mira = new TestUser("mira", "Mira Novak", "violet pinecone harbor");

        using var response = await visitor.RegisterAsync(mira, inviteToken: null);

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        await visitor.SignInAsync(mira);
    }

    [Fact]
    public async Task An_unusable_link_changes_nothing_while_registration_is_open()
    {
        using var visitor = app.CreateBrowser();

        using var response = await visitor.RegisterAsync(new TestUser("noor", "Noor", "violet pinecone harbor"), "no-such-token");

        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    [Theory]
    [InlineData("open", true)]
    [InlineData("invite-only", false)]
    [InlineData(null, false)]
    public async Task The_app_warns_while_registration_is_open(string? mode, bool warns)
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()));
        if (mode is not null)
        {
            settings["FLOWE_REGISTRATION"] = mode;
        }

        var log = new LogSink();
        await using var factory = new FloweAppFactory(settings, configureServices: log.Capture<OpenRegistrationWarning>);

        factory.StartServer();

        if (warns)
        {
            var warning = log.Entries.ShouldHaveSingleItem();
            warning.Level.ShouldBe(LogLevel.Warning);
            warning.Message.ShouldContain("anyone who can reach this server can create an account");
        }
        else
        {
            log.Entries.ShouldBeEmpty();
        }
    }

    [Theory]
    [InlineData("Open")]
    [InlineData("closed")]
    public async Task Any_other_mode_stops_the_app_at_startup(string mode)
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()))
        {
            ["FLOWE_REGISTRATION"] = mode,
        };
        await using var factory = new FloweAppFactory(settings);

        var exception = Should.Throw<OptionsValidationException>(factory.StartServer);

        exception.Message.ShouldContain("FLOWE_REGISTRATION");
    }
}
