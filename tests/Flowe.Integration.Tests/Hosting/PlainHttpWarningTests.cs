// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Integration.Tests.TestHost;
using Flowe.Web.Hosting;
using Microsoft.Extensions.Logging;

namespace Flowe.Integration.Tests.Hosting;

/// <summary>
/// Architecture: Security, Startup checks. A plain-HTTP public URL that other machines use gets a
/// prominent warning at startup: passwords and cookies would cross the network unencrypted.
/// </summary>
public sealed class PlainHttpWarningTests(PostgresServer postgres)
{
    [Theory]
    [InlineData("http://flowe.example.com", true)]
    [InlineData("http://192.168.1.20:8080", true)]
    [InlineData("https://flowe.example.com", false)]
    [InlineData("http://localhost:8080", false)]
    [InlineData("http://127.0.0.1:8080", false)]
    public async Task The_app_warns_about_a_plain_HTTP_public_URL_other_machines_use(string publicUrl, bool warns)
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()))
        {
            ["FLOWE_PUBLIC_BASE_URL"] = publicUrl,
        };
        var log = new LogSink();
        await using var factory = new FloweAppFactory(settings, configureServices: log.Capture<PlainHttpWarning>);

        factory.StartServer();

        if (warns)
        {
            var warning = log.Entries.ShouldHaveSingleItem();
            warning.Level.ShouldBe(LogLevel.Warning);
            warning.Message.ShouldContain("unencrypted");
        }
        else
        {
            log.Entries.ShouldBeEmpty();
        }
    }
}
