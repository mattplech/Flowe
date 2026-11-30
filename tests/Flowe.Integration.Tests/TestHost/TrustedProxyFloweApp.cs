// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Net;
using Flowe.Api.Transport;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// An app behind reverse proxies: one trusted network and one trusted address, a small per-IP
/// limit to tell clients apart by, a clock the tests move forward, and the untrusted-proxy
/// warnings collected for the tests to read.
/// </summary>
public sealed class TrustedProxyFloweApp(PostgresServer postgres) : FloweApp(postgres)
{
    public const int AnonymousRequestsPerMinute = 3;

    /// <summary>In the trusted network 10.0.0.0/24.</summary>
    public static readonly IPAddress ProxyInNetwork = IPAddress.Parse("10.0.0.7");

    /// <summary>Trusted on its own.</summary>
    public static readonly IPAddress SingleProxy = IPAddress.Parse("10.1.0.5");

    /// <summary>Neither.</summary>
    public static readonly IPAddress Stranger = IPAddress.Parse("192.0.2.50");

    /// <summary>Starts at the real time, so the cookies the app sets aren't already expired for the HTTP client.</summary>
    public FakeTimeProvider FakeClock { get; } = new(TimeProvider.System.GetUtcNow());

    public LogSink ProxyWarnings { get; } = new();

    protected override IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>
    {
        [TrustedProxiesOptions.Setting] = "10.0.0.0/24, 10.1.0.5",
        ["FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE"] = AnonymousRequestsPerMinute.ToString(CultureInfo.InvariantCulture),
    };

    protected override TimeProvider? Clock => FakeClock;

    protected override void ConfigureServices(IServiceCollection services) =>
        ProxyWarnings.Capture<UntrustedProxyWarning>(services);
}
