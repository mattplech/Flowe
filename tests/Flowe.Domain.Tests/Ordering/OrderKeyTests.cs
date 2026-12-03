// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using Flowe.Domain.Ordering;

namespace Flowe.Domain.Tests.Ordering;

/// <summary>
/// ADR 0008: the keys of the <c>fractional-indexing</c> package, checked against the vectors in
/// <c>tests/shared/order-keys.json</c>, which the web app's tests use too.
/// </summary>
public sealed class OrderKeyTests
{
    private static readonly JsonElement Vectors =
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "order-keys.json"))).RootElement;

    public static TheoryData<string?, string?, string?> Between { get; } = BetweenVectors();

    public static TheoryData<string?, string?, int, string> Many { get; } = ManyVectors();

    [Theory]
    [MemberData(nameof(Between))]
    public void Generates_the_reference_key_between_two_others(string? before, string? after, string? expected)
    {
        if (expected is null)
        {
            Should.Throw<Exception>(() => OrderKey.Between(Parse(before), Parse(after)))
                .ShouldBeAssignableTo<ArgumentException>();
            return;
        }

        OrderKey.Between(Parse(before), Parse(after)).Value.ShouldBe(expected);
    }

    [Theory]
    [MemberData(nameof(Many))]
    public void Generates_the_reference_keys_for_several_items(string? before, string? after, int count, string expected) =>
        string.Join(' ', OrderKey.ManyBetween(Parse(before), Parse(after), count).Select(key => key.Value)).ShouldBe(expected);

    [Fact]
    public void Compares_byte_by_byte_as_the_database_and_JavaScript_do()
    {
        // A culture-aware comparison would put "a0" after "Zz", which would scramble the board.
        var upper = OrderKey.Parse("Zz");
        var lower = OrderKey.Parse("a0");

        (upper < lower).ShouldBeTrue();
        upper.CompareTo(lower).ShouldBeLessThan(0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("a00")]
    [InlineData("0")]
    [InlineData("a-1")]
    [InlineData("A00000000000000000000000000")]
    public void Refuses_what_isnt_a_key(string value)
    {
        OrderKey.IsValid(value).ShouldBeFalse();
        Should.Throw<FormatException>(() => OrderKey.Parse(value));
    }

    /// <summary>Invalid neighbours count as an error, as they do in the reference implementation.</summary>
    private static OrderKey? Parse(string? value) =>
        value is null ? null
        : OrderKey.IsValid(value) ? OrderKey.Parse(value)
        : throw new ArgumentException($"{value} isn't a key.");

    private static TheoryData<string?, string?, string?> BetweenVectors()
    {
        var data = new TheoryData<string?, string?, string?>();
        foreach (var vector in Vectors.GetProperty("between").EnumerateArray())
        {
            data.Add(
                vector.GetProperty("a").GetString(),
                vector.GetProperty("b").GetString(),
                vector.TryGetProperty("key", out var key) ? key.GetString() : null);
        }

        return data;
    }

    private static TheoryData<string?, string?, int, string> ManyVectors()
    {
        var data = new TheoryData<string?, string?, int, string>();
        foreach (var vector in Vectors.GetProperty("many").EnumerateArray())
        {
            data.Add(
                vector.GetProperty("a").GetString(),
                vector.GetProperty("b").GetString(),
                vector.GetProperty("n").GetInt32(),
                string.Join(' ', vector.GetProperty("keys").EnumerateArray().Select(key => key.GetString())));
        }

        return data;
    }
}
