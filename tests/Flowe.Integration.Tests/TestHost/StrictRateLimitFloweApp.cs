// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Integration.Tests.TestHost;

/// <summary>An app with a small per-IP limit on the endpoints that need no sign-in.</summary>
public sealed class StrictRateLimitFloweApp(PostgresServer postgres) : FloweApp(postgres)
{
    public const int AnonymousRequestsPerMinute = 3;

    protected override IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>
    {
        ["FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE"] = AnonymousRequestsPerMinute.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };
}
