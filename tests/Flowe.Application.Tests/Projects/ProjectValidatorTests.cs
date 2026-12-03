// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Contracts;
using Flowe.Application.Projects.CheckProjectKey;
using Flowe.Application.Projects.CreateProject;

namespace Flowe.Application.Tests.Projects;

/// <summary>Requirements §7.1 and §5.5: every invalid field of a new project or a key check is reported.</summary>
public sealed class ProjectValidatorTests
{
    private static readonly CreateProject Valid = new("Marketing Website", null, "What is this project about?", Color.Teal);

    [Fact]
    public async Task Accepts_a_project_with_or_without_a_key()
    {
        (await Validate(Valid)).ShouldBeEmpty();
        (await Validate(Valid with { Key = "mw" })).ShouldBeEmpty();
    }

    [Fact]
    public async Task Reports_every_invalid_field_at_once() =>
        (await Validate(new CreateProject("", "W-1", new string('x', 20_001), (Color)99))).ShouldBe(
        [
            ("Name", "required"),
            ("Key", "invalid_characters"),
            ("Description", "too_long"),
            ("Color", "EnumValidator"),
        ],
        ignoreOrder: true);

    [Theory]
    [InlineData("WEB", null)]
    [InlineData(null, "Marketing Website")]
    public async Task A_key_check_takes_a_key_or_a_name(string? key, string? name) =>
        (await Validate(new CheckProjectKey(key, name))).ShouldBeEmpty();

    [Fact]
    public async Task A_key_check_refuses_both_or_neither()
    {
        (await Validate(new CheckProjectKey("WEB", "Website"))).ShouldBe([("Key", "key_or_name")]);
        (await Validate(new CheckProjectKey(null, null))).ShouldBe([("Key", "key_or_name")]);
    }

    [Fact]
    public async Task A_key_check_refuses_an_invalid_key() =>
        (await Validate(new CheckProjectKey("123", null))).ShouldBe([("Key", "no_letter")]);

    private static async Task<List<(string Field, string Code)>> Validate(CreateProject request)
    {
        var result = await new CreateProjectValidator().ValidateAsync(request, TestContext.Current.CancellationToken);
        return [.. result.Errors.Select(error => (error.PropertyName, error.ErrorCode))];
    }

    private static async Task<List<(string Field, string Code)>> Validate(CheckProjectKey request)
    {
        var result = await new CheckProjectKeyValidator().ValidateAsync(request, TestContext.Current.CancellationToken);
        return [.. result.Errors.Select(error => (error.PropertyName, error.ErrorCode))];
    }
}
