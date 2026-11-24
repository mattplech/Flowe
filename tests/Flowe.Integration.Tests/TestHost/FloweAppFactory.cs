// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// The real app in process, configured only through its settings, so it starts exactly like
/// production: migrations, runtime role and connection pool included. The given settings come last,
/// so they override the defaults set here. The one replaced service is the clock, for tests that
/// fast-forward time (ADR 0024).
/// </summary>
internal sealed class FloweAppFactory(IReadOnlyDictionary<string, string> settings, TimeProvider? clock = null)
    : WebApplicationFactory<Program>
{
    public static readonly Uri PublicUrl = new("https://flowe.test");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Production);
        builder.UseSetting("FLOWE_PUBLIC_BASE_URL", PublicUrl.ToString());
        builder.UseSetting("FLOWE_LOG_LEVEL", "Warning");

        // Tests sign in far more often than people do; RateLimitTests checks the real limit.
        builder.UseSetting("FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE", "100000");
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }

        if (clock is not null)
        {
            builder.ConfigureTestServices(services => services.AddSingleton(clock));
        }
    }
}
