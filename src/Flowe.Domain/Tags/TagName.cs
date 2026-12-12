// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Tags;

/// <summary>
/// The name of a tag or a project tag: single-line, and unique among the project's tags or project
/// tags regardless of letter case (requirements §7.1, §8.6).
/// </summary>
public sealed record TagName
{
    public const int MinLength = 1;
    public const int MaxLength = 32;

    private TagName(string value) => Value = value;

    public string Value { get; }

    public static DomainError? Check(string? value)
    {
        var normalized = Text.Normalize(value ?? "");
        return Text.CheckLength(normalized, MinLength, MaxLength) ?? Text.CheckSingleLine(normalized);
    }

    /// <summary>Creates a tag name from a value that has passed <see cref="Check"/>.</summary>
    public static TagName Create(string value) =>
        Check(value) is { } error
            ? throw new ArgumentException($"Not a valid tag name: {error.Message}", nameof(value))
            : new TagName(Text.Normalize(value));

    /// <summary>Whether two names are the same regardless of letter case, like the database's unique indexes on the lower-case name.</summary>
    public bool SameAs(TagName other) =>
        string.Equals(Value.ToLowerInvariant(), other.Value.ToLowerInvariant(), StringComparison.Ordinal);

    public override string ToString() => Value;
}
