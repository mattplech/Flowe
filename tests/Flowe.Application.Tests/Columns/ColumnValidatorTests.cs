// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Columns.UpdateColumn;
using Flowe.Application.Common.Contracts;

namespace Flowe.Application.Tests.Columns;

/// <summary>Requirements §8.2 and §5.5: every invalid field of a column edit is reported, by its name in the body.</summary>
public sealed class ColumnValidatorTests
{
    [Fact]
    public async Task Accepts_a_name_a_color_or_both() =>
        (await Validate(new ColumnChanges("Review", Color.Violet, 3))).ShouldBeEmpty();

    [Fact]
    public async Task Accepts_an_edit_without_a_version() =>
        (await Validate(new ColumnChanges("Review", null, null))).ShouldBeEmpty();

    [Fact]
    public async Task Reports_every_invalid_field_at_once() =>
        (await Validate(new ColumnChanges(new string('x', 51), (Color)99, 0))).ShouldBe(
        [
            ("Name", "too_long"),
            ("Color", "EnumValidator"),
            ("Version", "out_of_range"),
        ],
        ignoreOrder: true);

    [Fact]
    public async Task Refuses_a_blank_name() =>
        (await Validate(new ColumnChanges("   ", null, null))).ShouldBe([("Name", "required")]);

    private static async Task<(string Field, string Code)[]> Validate(ColumnChanges changes)
    {
        var validator = new UpdateColumnValidator();
        var result = await validator.ValidateAsync(new UpdateColumn("WEB", Guid.NewGuid(), changes), TestContext.Current.CancellationToken);
        return [.. result.Errors.Select(error => (error.PropertyName, error.ErrorCode))];
    }
}
