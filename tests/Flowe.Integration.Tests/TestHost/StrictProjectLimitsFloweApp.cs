// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>An app where a user may own few projects and check few project keys.</summary>
public sealed class StrictProjectLimitsFloweApp(PostgresServer postgres) : FloweApp(postgres)
{
    public const int MaxOwnedProjects = 2;
    public const int KeyChecksPerMinute = 3;

    protected override IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>
    {
        ["FLOWE_MAX_OWNED_PROJECTS_PER_USER"] = MaxOwnedProjects.ToString(CultureInfo.InvariantCulture),
        ["FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_MINUTE"] = KeyChecksPerMinute.ToString(CultureInfo.InvariantCulture),
    };
}
