// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Projects;

namespace Flowe.Domain.Tests.Projects;

/// <summary>Requirements §7.1: 2–7 uppercase ASCII letters and digits, with at least one letter.</summary>
public sealed class ProjectKeyTests
{
    [Theory]
    [InlineData("WEB")]
    [InlineData("MW")]
    [InlineData("WEBSITE")]
    [InlineData("2D")]
    [InlineData("Q1")]
    public void Accepts_valid_keys(string value) => ProjectKey.Check(value).ShouldBeNull();

    [Fact]
    public void Converts_input_to_uppercase() => ProjectKey.Create(" web ").Value.ShouldBe("WEB");

    [Theory]
    [InlineData("W", "too_short")]
    [InlineData("WEBSITE1", "too_long")]
    [InlineData("WE-B", "invalid_characters")]
    [InlineData("ÚKO", "invalid_characters")]
    [InlineData("123", "no_letter")]
    [InlineData("", "required")]
    public void Refuses_invalid_keys(string value, string code) => ProjectKey.Check(value)!.Code.ShouldBe(code);
}
