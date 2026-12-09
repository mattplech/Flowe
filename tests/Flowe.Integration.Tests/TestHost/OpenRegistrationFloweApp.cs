// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Integration.Tests.TestHost;

/// <summary>An app where anyone may register (requirements §6.3).</summary>
public sealed class OpenRegistrationFloweApp(PostgresServer postgres) : FloweApp(postgres)
{
    protected override IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>
    {
        ["FLOWE_REGISTRATION"] = "open",
    };
}
