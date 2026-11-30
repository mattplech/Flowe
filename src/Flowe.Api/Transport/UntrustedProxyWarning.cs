// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Flowe.Api.Transport;

/// <summary>
/// Warns, at most once an hour, when a request carries <c>X-Forwarded-For</c> but its sender isn't
/// a trusted proxy (architecture: Security). That almost always means a reverse proxy that isn't
/// listed in <see cref="TrustedProxiesOptions.Setting"/>: every user then appears to come from the
/// proxy's address and shares its rate limits, and behind an HTTPS proxy the HTTPS redirect loops.
/// Runs before the forwarded headers are applied, so it sees the real sender.
/// </summary>
internal sealed partial class UntrustedProxyWarning(
    RequestDelegate next,
    IOptions<TrustedProxiesOptions> proxies,
    TimeProvider clock,
    ILogger<UntrustedProxyWarning> logger)
{
    private static readonly TimeSpan Interval = TimeSpan.FromHours(1);

    private long _nextWarningTicks = long.MinValue;

    public Task InvokeAsync(HttpContext http)
    {
        if (http.Request.Headers.ContainsKey(ForwardedHeadersDefaults.XForwardedForHeaderName)
            && http.Connection.RemoteIpAddress is { } sender
            && !proxies.Value.Trusts(sender))
        {
            WarnAtMostHourly(sender);
        }

        return next(http);
    }

    private void WarnAtMostHourly(IPAddress sender)
    {
        var now = clock.GetUtcNow().UtcTicks;
        var due = Interlocked.Read(ref _nextWarningTicks);
        if (now >= due && Interlocked.CompareExchange(ref _nextWarningTicks, now + Interval.Ticks, due) == due)
        {
            LogUntrustedProxy(logger, sender.IsIPv4MappedToIPv6 ? sender.MapToIPv4() : sender, TrustedProxiesOptions.Setting);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "A request carried X-Forwarded-For but came from {Sender}, which isn't a trusted proxy, so the header "
            + "was ignored. If Flowe runs behind a reverse proxy at that address, add it to {Setting}; until then "
            + "every user appears to come from the proxy's address. This warning repeats at most once an hour.")]
    private static partial void LogUntrustedProxy(ILogger logger, IPAddress sender, string setting);
}
