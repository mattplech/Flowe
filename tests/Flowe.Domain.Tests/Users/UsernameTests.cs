// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Domain.Tests.Users;

/// <summary>Requirements §6.1 and the architecture's limits: 3–32 ASCII letters and digits.</summary>
public sealed class UsernameTests
{
    [Theory]
    [InlineData("abc")]
    [InlineData("Jana")]
    [InlineData("jana2026")]
    [InlineData("A1234567890123456789012345678901")]
    public void Accepts_ascii_letters_and_digits_of_3_to_32_characters(string value) =>
        Username.Check(value).ShouldBeNull();

    [Theory]
    [InlineData("", "required")]
    [InlineData("   ", "required")]
    [InlineData(null, "required")]
    [InlineData("ab", "too_short")]
    [InlineData("A12345678901234567890123456789012", "too_long")]
    [InlineData("jana novak", "invalid_characters")]
    [InlineData("jana.novak", "invalid_characters")]
    [InlineData("jana-novak", "invalid_characters")]
    [InlineData("Šárka", "invalid_characters")]
    public void Refuses_anything_else(string? value, string code) =>
        Username.Check(value)!.Code.ShouldBe(code);

    [Fact]
    public void Surrounding_spaces_are_trimmed() =>
        Username.Create("  Jana  ").Value.ShouldBe("Jana");

    [Fact]
    public void Keeps_its_letter_case_but_is_unique_regardless_of_it() =>
        Username.Create("Jana").Normalized.ShouldBe(Username.Create("JANA").Normalized);

    [Fact]
    public void Creating_an_invalid_username_is_a_programming_error() =>
        Should.Throw<ArgumentException>(() => Username.Create("no spaces allowed"));
}
