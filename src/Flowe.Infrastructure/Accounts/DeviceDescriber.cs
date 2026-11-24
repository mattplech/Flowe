// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using MyCSharp.HttpUserAgentParser;

namespace Flowe.Infrastructure.Accounts;

/// <summary>"Firefox on Windows", for the session list (architecture: Browser sessions and CSRF protection).</summary>
internal sealed class DeviceDescriber : IDeviceDescriber
{
    private const string Unknown = "Unknown device";

    public string Describe(string? userAgent)
    {
        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return Unknown;
        }

        var parsed = HttpUserAgentParser.Parse(userAgent);
        return (parsed.Name, parsed.Platform?.Name) switch
        {
            ({ } browser, { } platform) => $"{browser} on {platform}",
            ({ } browser, null) => browser,
            (null, { } platform) => platform,
            _ => Unknown,
        };
    }
}
