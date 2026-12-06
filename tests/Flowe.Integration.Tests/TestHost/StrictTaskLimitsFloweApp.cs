// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>An app where a project may hold few tasks.</summary>
public sealed class StrictTaskLimitsFloweApp(PostgresServer postgres) : FloweApp(postgres)
{
    public const int MaxTasks = 2;

    protected override IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>
    {
        ["FLOWE_MAX_TASKS_PER_PROJECT"] = MaxTasks.ToString(CultureInfo.InvariantCulture),
    };
}
