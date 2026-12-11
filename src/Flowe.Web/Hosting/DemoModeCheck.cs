// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api;
using Flowe.Application.Demo;
using Microsoft.Extensions.Options;

namespace Flowe.Web.Hosting;

/// <summary>
/// The demo accounts share a published password, so demo mode is accepted only while the public URL
/// is a loopback address, where nobody else can use the app; anywhere else the app refuses to start
/// (requirements §4.6, ADR 0046).
/// </summary>
internal static class DemoModeCheck
{
    public static void Run(IServiceProvider services)
    {
        var publicUrl = services.GetRequiredService<IOptions<PublicUrlOptions>>().Value.BaseUrl;

        if (services.GetRequiredService<DemoSettings>().Enabled && publicUrl is not { IsLoopback: true })
        {
            throw new InvalidOperationException(
                $"FLOWE_DEMO is true, but demo mode works only while FLOWE_PUBLIC_BASE_URL is a local address, "
                + $"not {publicUrl}: every demo account's password is published. Remove FLOWE_DEMO to run Flowe for others.");
        }
    }
}
