// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Setup.CompleteSetup;
using NSubstitute;

namespace Flowe.Application.Tests.Setup;

public sealed class CompleteSetupValidatorTests
{
    private static readonly CompleteSetup Valid = new("K7QD-M2XW-9FHR", "jana", "Jana Nováková", "correct horse battery", "Europe/Prague");

    private readonly IPasswordStrength _passwordStrength = Substitute.For<IPasswordStrength>();

    [Fact]
    public async Task Accepts_a_valid_request() =>
        (await Validate(Valid)).ShouldBeEmpty();

    [Fact]
    public async Task Reports_every_invalid_field_at_once()
    {
        var errors = await Validate(new CompleteSetup("", "j", "", "short", "Mars/Olympus"));

        errors.ShouldBe(
        [
            ("SetupCode", "required"),
            ("Username", "too_short"),
            ("DisplayName", "required"),
            ("Password", "too_short"),
            ("TimeZone", "unknown_time_zone"),
        ],
        ignoreOrder: true);
    }

    [Fact]
    public async Task Refuses_a_password_that_contains_the_username() =>
        (await Validate(Valid with { Password = "my-JANA-password" })).ShouldBe([("Password", "contains_username")]);

    [Fact]
    public async Task Refuses_a_password_that_is_too_weak()
    {
        _passwordStrength.IsTooWeak("testpassword123", Arg.Any<IReadOnlyCollection<string>>()).Returns(true);

        (await Validate(Valid with { Password = "testpassword123" })).ShouldBe([("Password", "too_weak")]);
    }

    [Fact]
    public async Task Estimates_the_strength_with_the_username_and_the_display_name()
    {
        await Validate(Valid);

        _passwordStrength.Received().IsTooWeak(
            Valid.Password,
            Arg.Is<IReadOnlyCollection<string>>(inputs => inputs.SequenceEqual(new[] { Valid.Username, Valid.DisplayName })));
    }

    private async Task<List<(string Field, string Code)>> Validate(CompleteSetup request)
    {
        var result = await new CompleteSetupValidator(_passwordStrength).ValidateAsync(request, TestContext.Current.CancellationToken);
        return [.. result.Errors.Select(error => (error.PropertyName, error.ErrorCode))];
    }
}
