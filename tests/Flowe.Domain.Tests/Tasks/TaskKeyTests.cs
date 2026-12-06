// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;

namespace Flowe.Domain.Tests.Tasks;

/// <summary>Requirements §8.3 and architecture: Identifiers: task keys are the project key and a number.</summary>
public sealed class TaskKeyTests
{
    [Fact]
    public void A_task_key_is_the_project_key_a_hyphen_and_the_number() =>
        TaskKey.Of(ProjectKey.Create("WEB"), 42).Value.ShouldBe("WEB-42");

    [Theory]
    [InlineData("WEB-42", "WEB", 42)]
    [InlineData(" web-7 ", "WEB", 7)]
    [InlineData("A1-1000000", "A1", 1_000_000)]
    public void Task_keys_are_read_in_any_letter_case(string value, string project, long number)
    {
        var key = TaskKey.TryParse(value).ShouldNotBeNull();

        (key.Project.Value, key.Number).ShouldBe((project, number));
    }

    [Theory]
    [InlineData("WEB")]
    [InlineData("WEB-")]
    [InlineData("-42")]
    [InlineData("WEB-042")]
    [InlineData("WEB-0")]
    [InlineData("WEB-+4")]
    [InlineData("WEB-4x")]
    [InlineData("W-4")]
    [InlineData("TOOLONGKEY-4")]
    [InlineData("WEB-99999999999999999999")]
    [InlineData("0193a0c0-0000-7000-8000-000000000002")]
    public void Anything_else_is_not_a_task_key(string value) =>
        TaskKey.TryParse(value).ShouldBeNull();
}
