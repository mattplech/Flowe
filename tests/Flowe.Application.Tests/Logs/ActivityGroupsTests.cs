// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;
using Flowe.Application.Logs;

namespace Flowe.Application.Tests.Logs;

/// <summary>Requirements §10.1: the action type filter offers groups, so every action must be in one.</summary>
public sealed class ActivityGroupsTests
{
    [Fact]
    public void Every_action_belongs_to_exactly_one_group()
    {
        var actions = typeof(ActivityActions).GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field => (string)field.GetRawConstantValue()!)
            .Order(StringComparer.Ordinal);
        var grouped = Enum.GetValues<ActivityGroup>().SelectMany(ActivityGroups.ActionsOf).Order(StringComparer.Ordinal);

        grouped.ShouldBe(actions);
    }
}
