// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Projects;

namespace Flowe.Domain.Tests.Projects;

/// <summary>Requirements §7.1 and architecture, Task numbers and project keys: how keys are generated.</summary>
public sealed class ProjectKeyGeneratorTests
{
    [Theory]
    [InlineData("Marketing Website", "MW")]
    [InlineData("Website", "WEB")]
    [InlineData("Úkoly", "UKO")]
    [InlineData("Mobile App 2.0", "MA20")]
    [InlineData("A very long project name here", "AVLP")]
    [InlineData("Q1", "Q1")]
    [InlineData("2026 Roadmap", "2R")]
    [InlineData("api-gateway migration", "AGM")]
    public void Takes_initials_or_the_start_of_a_single_word(string name, string expected) =>
        ProjectKeyGenerator.BaseKey(name).ShouldBe(expected);

    [Theory]
    [InlineData("")]
    [InlineData("A")]
    [InlineData("123")]
    [InlineData("日本語")]
    [InlineData("!!!")]
    public void Yields_no_key_for_names_without_a_usable_one(string name) =>
        ProjectKeyGenerator.BaseKey(name).ShouldBeNull();

    [Fact]
    public void Appends_numbers_until_a_key_is_free() =>
        ProjectKeyGenerator.Candidates("Website").Take(4).ShouldBe(["WEB", "WEB1", "WEB2", "WEB3"]);

    [Fact]
    public void Gives_names_without_a_usable_key_generic_keys() =>
        ProjectKeyGenerator.Candidates("日本語").Take(3).ShouldBe(["P1", "P2", "P3"]);

    [Fact]
    public void Never_makes_a_key_longer_than_seven_characters()
    {
        var candidates = ProjectKeyGenerator.Candidates("Mobile App 2.0").Take(2_000).ToList();

        candidates.ShouldAllBe(candidate => ProjectKey.IsValid(candidate));
        candidates.ShouldContain("MA20999");
        candidates.ShouldNotContain("MA201000");
        candidates.ShouldContain("P1");
    }
}
