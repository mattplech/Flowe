// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Domain.Tests.Users;

/// <summary>Requirements §6.1: 12–128 characters, no composition rules, never the username.</summary>
public sealed class PasswordRulesTests
{
    [Theory]
    [InlineData("correct horse")]
    [InlineData("aaaaaaaaaaaa")]
    [InlineData("  spaces count  ")]
    public void Accepts_any_password_of_12_to_128_characters(string password) =>
        PasswordRules.Check(password, "jana").ShouldBeNull();

    [Fact]
    public void Accepts_128_characters_and_refuses_129()
    {
        PasswordRules.Check(new string('x', 128), "jana").ShouldBeNull();
        PasswordRules.Check(new string('x', 129), "jana")!.Code.ShouldBe("too_long");
    }

    [Fact]
    public void Refuses_11_characters() =>
        PasswordRules.Check("short-pass1", "jana")!.Code.ShouldBe("too_short");

    [Fact]
    public void Counts_characters_rather_than_UTF16_code_units() =>
        PasswordRules.Check(string.Concat(Enumerable.Repeat("\U0001F511", 6)), "jana")!.Code.ShouldBe("too_short");

    [Theory]
    [InlineData("jana")]
    [InlineData("JANA")]
    public void Refuses_passwords_that_contain_the_username_in_any_letter_case(string username) =>
        PasswordRules.Check("my-Jana-password", username)!.Code.ShouldBe("contains_username");

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    public void Is_required(string? password) => PasswordRules.Check(password, "jana")!.Code.ShouldBe("required");
}
