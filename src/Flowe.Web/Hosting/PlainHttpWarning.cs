// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api;
using Microsoft.Extensions.Options;

namespace Flowe.Web.Hosting;

/// <summary>
/// A startup check (architecture: Security): a plain-HTTP public URL anywhere but on the machine
/// itself means passwords and session cookies cross the network unencrypted, so the app says so.
/// </summary>
internal sealed partial class PlainHttpWarning
{
    private PlainHttpWarning()
    {
    }

    public static void Run(IServiceProvider services)
    {
        var publicUrl = services.GetRequiredService<IOptions<PublicUrlOptions>>().Value;
        if (!publicUrl.IsHttps && publicUrl.BaseUrl is { IsLoopback: false } url)
        {
            LogPlainHttp(services.GetRequiredService<ILogger<PlainHttpWarning>>(), url);
        }
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "===== UNENCRYPTED ===== FLOWE_PUBLIC_BASE_URL is {PublicUrl}, plain HTTP on an address other "
            + "machines use: passwords and session cookies cross the network unencrypted. Serve Flowe over HTTPS, "
            + "for example with the included Caddy service (see the README). =====")]
    private static partial void LogPlainHttp(ILogger logger, Uri publicUrl);
}
