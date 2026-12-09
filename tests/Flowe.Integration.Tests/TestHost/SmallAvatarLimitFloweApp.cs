// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Integration.Tests.TestHost;

/// <summary>An app that takes avatars of at most 1 MB, so a test needn't send 5 MB to reach the limit.</summary>
public sealed class SmallAvatarLimitFloweApp(PostgresServer postgres) : FloweApp(postgres)
{
    protected override IReadOnlyDictionary<string, string> Settings { get; } =
        new Dictionary<string, string> { ["FLOWE_MAX_AVATAR_SIZE_MB"] = "1" };
}
