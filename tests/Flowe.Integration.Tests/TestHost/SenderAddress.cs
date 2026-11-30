// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// The address a request comes from, before any proxy header is applied. Kestrel always knows
/// it; the test server doesn't, and ASP.NET Core's forwarded-headers middleware would believe a
/// sender without an address. So every request gets <see cref="Default"/>, or the address a test
/// names in <see cref="Header"/>, before the app's own middleware runs.
/// </summary>
internal sealed class SenderAddress : IStartupFilter
{
    public const string Header = "X-Test-Sender-Address";

    public static readonly IPAddress Default = IPAddress.Parse("203.0.113.10");

    public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
    {
        app.Use((http, nextMiddleware) =>
        {
            http.Connection.RemoteIpAddress = http.Request.Headers.TryGetValue(Header, out var named)
                ? IPAddress.Parse(named.ToString())
                : Default;
            http.Request.Headers.Remove(Header);
            return nextMiddleware(http);
        });
        next(app);
    };
}
