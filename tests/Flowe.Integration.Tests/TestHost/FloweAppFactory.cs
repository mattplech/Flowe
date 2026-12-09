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
/// so they override the defaults set here. The replaced services are the clock, for tests that
/// fast-forward time (ADR 0024), and loggers whose entries a test reads. Every request comes from
/// an address, as it does under Kestrel (see <see cref="SenderAddress"/>), and clients talk to the
/// public URL unless a test chooses another address. Each app keeps its files in a directory of
/// its own, deleted with it, so the orphaned files job of one never sees another's files.
/// </summary>
internal sealed class FloweAppFactory : WebApplicationFactory<Program>
{
    public static readonly Uri PublicUrl = new("https://flowe.test");

    private readonly IReadOnlyDictionary<string, string> _settings;
    private readonly TimeProvider? _clock;
    private readonly Action<IServiceCollection>? _configureServices;

    /// <summary>Where this app keeps its files (<c>FLOWE_FILES_DIRECTORY</c>).</summary>
    public string FilesDirectory { get; } = Path.Combine(Path.GetTempPath(), "flowe-tests", Guid.NewGuid().ToString("N"));

    public FloweAppFactory(
        IReadOnlyDictionary<string, string> settings,
        TimeProvider? clock = null,
        Action<IServiceCollection>? configureServices = null)
    {
        _settings = settings;
        _clock = clock;
        _configureServices = configureServices;
        ClientOptions.BaseAddress = PublicUrl;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(Environments.Production);
        builder.UseSetting("FLOWE_PUBLIC_BASE_URL", PublicUrl.ToString());
        builder.UseSetting("FLOWE_LOG_LEVEL", "Warning");
        builder.UseSetting("FLOWE_FILES_DIRECTORY", FilesDirectory);

        // Tests sign in far more often than people do; RateLimitTests checks the real limit.
        builder.UseSetting("FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE", "100000");
        foreach (var (key, value) in _settings)
        {
            builder.UseSetting(key, value);
        }

        builder.ConfigureTestServices(services =>
        {
            services.AddTransient<IStartupFilter, SenderAddress>();
            if (_clock is not null)
            {
                services.AddSingleton(_clock);
            }

            _configureServices?.Invoke(services);
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(FilesDirectory))
        {
            Directory.Delete(FilesDirectory, recursive: true);
        }
    }
}
