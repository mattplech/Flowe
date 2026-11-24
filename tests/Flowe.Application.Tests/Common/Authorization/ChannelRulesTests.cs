// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;

namespace Flowe.Application.Tests.Common.Authorization;

/// <summary>
/// The channel table of requirements §6.10 and the architecture's Channels section, copied by
/// hand, so the production rule is compared with the requirements rather than with itself (ADR 0024).
/// </summary>
public sealed class ChannelRulesTests
{
    public static TheoryData<OperationCategory, bool, bool, bool, bool> RequirementsTable { get; } = new()
    {
        // Category                                       Browser  REST API  MCP    System
        { OperationCategory.ProjectWork,                 true,    true,     true,  false },
        { OperationCategory.PersonalSettings,            true,    true,     true,  false },
        { OperationCategory.ReadOnlyAdministration,      true,    true,     true,  false },
        { OperationCategory.Membership,                  true,    false,    false, false },
        { OperationCategory.DestructiveAdministrative,   true,    false,    false, false },
        { OperationCategory.SignInAndCredentials,        true,    false,    false, false },
        { OperationCategory.Anonymous,                   true,    false,    false, false },
        { OperationCategory.Internal,                    false,   false,    false, true },
    };

    [Theory]
    [MemberData(nameof(RequirementsTable))]
    public void Each_category_is_allowed_on_the_channels_the_requirements_list(
        OperationCategory category,
        bool browser,
        bool restApi,
        bool mcp,
        bool system)
    {
        ChannelRules.Allows(category, AccessChannel.Browser).ShouldBe(browser);
        ChannelRules.Allows(category, AccessChannel.RestApi).ShouldBe(restApi);
        ChannelRules.Allows(category, AccessChannel.Mcp).ShouldBe(mcp);
        ChannelRules.Allows(category, AccessChannel.System).ShouldBe(system);
    }

    [Fact]
    public void The_table_covers_every_category() =>
        RequirementsTable.Select(row => (OperationCategory)row.Data.Item1).Order()
            .ShouldBe(Enum.GetValues<OperationCategory>().Order());
}
