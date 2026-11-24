// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;

namespace Flowe.Application.Common.Authorization;

/// <summary>The channel matrix of requirements §6.10 (architecture: Authorization, Channels).</summary>
public static class ChannelRules
{
    public static bool Allows(OperationCategory category, AccessChannel channel) => (category, channel) switch
    {
        // The System channel and internal operations belong only to each other.
        (OperationCategory.Internal, AccessChannel.System) => true,
        (OperationCategory.Internal, _) or (_, AccessChannel.System) => false,

        (_, AccessChannel.Browser) => true,
        (OperationCategory.ProjectWork
            or OperationCategory.PersonalSettings
            or OperationCategory.ReadOnlyAdministration, AccessChannel.RestApi or AccessChannel.Mcp) => true,

        // Membership, destructive and credential operations are browser-only; anonymous ones don't apply to tokens.
        _ => false,
    };
}
