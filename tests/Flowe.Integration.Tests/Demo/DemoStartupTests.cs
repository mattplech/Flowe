// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Demo;
using Flowe.Infrastructure.Persistence;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Flowe.Integration.Tests.Demo;

/// <summary>Requirements §4.6, ADR 0046: when demo mode adds its sample data, and where it refuses to run.</summary>
public sealed class DemoStartupTests(PostgresServer postgres)
{
    [Theory]
    [InlineData("https://flowe.example.com")]
    [InlineData("http://192.168.1.20:8080")]
    public void The_app_refuses_demo_mode_for_a_public_address(string publicUrl)
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor("postgres"))
        {
            ["FLOWE_DEMO"] = "true",
            ["FLOWE_PUBLIC_BASE_URL"] = publicUrl,
        };
        using var app = new FloweAppFactory(settings);

        var exception = Should.Throw<InvalidOperationException>(app.StartServer);

        exception.Message.ShouldContain("FLOWE_DEMO is true, but demo mode works only while FLOWE_PUBLIC_BASE_URL is a local address");
    }

    [Fact]
    public async Task Each_start_logs_the_accounts_and_a_later_start_adds_nothing()
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()));
        foreach (var (key, value) in DemoFloweApp.DemoSettings)
        {
            settings[key] = value;
        }

        var firstLog = new LogSink();
        await using (var first = new FloweAppFactory(settings, configureServices: firstLog.Capture<DemoStartup>))
        {
            first.StartServer();
        }

        var secondLog = new LogSink();
        await using var second = new FloweAppFactory(settings, configureServices: secondLog.Capture<DemoStartup>);
        second.StartServer();

        var added = firstLog.Entries.ShouldHaveSingleItem();
        added.Level.ShouldBe(LogLevel.Warning);
        added.Message.ShouldContain("Sample data added");
        added.Message.ShouldContain(DemoAccounts.Password);
        var skipped = secondLog.Entries.ShouldHaveSingleItem();
        skipped.Message.ShouldContain("already set up, so no sample data was added");
        skipped.Message.ShouldContain(DemoAccounts.Summary);
        await using var scope = second.Services.CreateAsyncScope();
        var projects = await scope.ServiceProvider.GetRequiredService<FloweDbContext>().Database
            .SqlQuery<int>($"SELECT count(*)::int AS \"Value\" FROM projects")
            .SingleAsync(TestContext.Current.CancellationToken);
        projects.ShouldBe(4);
    }
}
