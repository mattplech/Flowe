// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Columns;

/// <summary>A column's name: single-line, and unique within its project regardless of letter case (requirements §8.2).</summary>
public sealed record ColumnName
{
    public const int MinLength = 1;
    public const int MaxLength = 50;

    private ColumnName(string value) => Value = value;

    public string Value { get; }

    public static DomainError? Check(string? value)
    {
        var normalized = Text.Normalize(value ?? "");
        return Text.CheckLength(normalized, MinLength, MaxLength) ?? Text.CheckSingleLine(normalized);
    }

    /// <summary>Creates a column name from a value that has passed <see cref="Check"/>.</summary>
    public static ColumnName Create(string value) =>
        Check(value) is { } error
            ? throw new ArgumentException($"Not a valid column name: {error.Message}", nameof(value))
            : new ColumnName(Text.Normalize(value));

    public override string ToString() => Value;
}
