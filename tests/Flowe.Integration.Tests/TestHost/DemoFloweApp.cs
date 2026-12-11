// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// An app in demo mode (requirements §4.6), which enters its sample data as it starts. Demo mode
/// needs a loopback public URL, so browsers talk to <see cref="LocalUrl"/>. The strictest password
/// setting shows that the published password passes it.
/// </summary>
public sealed class DemoFloweApp(PostgresServer postgres) : FloweApp(postgres)
{
    public static readonly Uri LocalUrl = new("http://localhost");

    protected override IReadOnlyDictionary<string, string> Settings { get; } = DemoSettings;

    public static IReadOnlyDictionary<string, string> DemoSettings { get; } = new Dictionary<string, string>
    {
        ["FLOWE_DEMO"] = "true",
        ["FLOWE_PUBLIC_BASE_URL"] = LocalUrl.ToString(),
        ["FLOWE_PASSWORD_MIN_STRENGTH"] = "4",
    };

    /// <summary>A browser at the demo's local address.</summary>
    public Browser CreateLocalBrowser() => new(CreateClient(address: LocalUrl), "http://localhost");
}
