// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Domain.Tests.Users;

/// <summary>
/// Display names allow diacritics, spaces and punctuation, but not characters that are invisible
/// or change how the text around them is displayed (architecture: Domain model, Limits). The
/// invisible characters are written as escapes, so the tests show what they contain.
/// </summary>
public sealed class DisplayNameTests
{
    [Theory]
    [InlineData("Jana Nováková")]
    [InlineData("O'Brien, Seán")]
    [InlineData("محمد")]
    [InlineData("J")]
    public void Accepts_names_people_have(string value) => DisplayName.Check(value).ShouldBeNull();

    [Theory]
    [InlineData("Jana \U0001F469\u200D\U0001F4BB")]
    [InlineData("می\u200Cخواهم")]
    public void Accepts_the_joiners_that_emoji_and_some_scripts_need(string value) =>
        DisplayName.Check(value).ShouldBeNull();

    [Theory]
    [InlineData("Jana\nNováková")]
    [InlineData("Jana\tNováková")]
    [InlineData("Jana\u202ENováková")]
    [InlineData("Jana\u2066Nováková")]
    [InlineData("Jana\u200ENováková")]
    [InlineData("Jana\u061CNováková")]
    [InlineData("Jana\u200BNováková")]
    [InlineData("Jana\u2060Nováková")]
    [InlineData("Jana\u00ADNováková")]
    [InlineData("Jana\uFEFFNováková")]
    public void Refuses_control_direction_and_invisible_characters(string value) =>
        DisplayName.Check(value)!.Code.ShouldBe("invalid_characters");

    /// <summary>Built in code: xUnit would turn an unpaired surrogate in test data into a valid character.</summary>
    [Fact]
    public void Refuses_text_that_isnt_valid_UTF16() =>
        DisplayName.Check("Jana" + (char)0xD800)!.Code.ShouldBe("invalid_characters");

    [Fact]
    public void Is_trimmed_and_normalized_to_NFC()
    {
        var decomposed = "  Nova\u0301kova\u0301  ";

        DisplayName.Create(decomposed).Value.ShouldBe("Nováková");
    }

    [Fact]
    public void Counts_characters_as_the_database_does()
    {
        var sixtyFourEmoji = string.Concat(Enumerable.Repeat("\U0001F600", 64));

        DisplayName.Check(sixtyFourEmoji).ShouldBeNull();
        DisplayName.Check(sixtyFourEmoji + "a")!.Code.ShouldBe("too_long");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Is_required(string value) => DisplayName.Check(value)!.Code.ShouldBe("required");
}
