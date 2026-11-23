// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Hosting;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// The real app in process, configured only through its settings, so it starts exactly like
/// production: migrations, runtime role and connection pool included. The given settings come last,
/// so they override the defaults set here.
/// </summary>
internal sealed class FloweAppFactory(IReadOnlyDictionary<string, string> settings) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Production);
        builder.UseSetting("FLOWE_PUBLIC_BASE_URL", "https://flowe.test");
        builder.UseSetting("FLOWE_LOG_LEVEL", "Warning");
        foreach (var (key, value) in settings)
        {
            builder.UseSetting(key, value);
        }
    }
}
