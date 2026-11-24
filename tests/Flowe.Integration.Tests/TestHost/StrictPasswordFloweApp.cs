// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Integration.Tests.TestHost;

/// <summary>An app that needs the strongest passwords, a zxcvbn score of 4.</summary>
public sealed class StrictPasswordFloweApp(PostgresServer postgres) : FloweApp(postgres)
{
    protected override IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>
    {
        ["FLOWE_PASSWORD_MIN_STRENGTH"] = "4",
    };
}
