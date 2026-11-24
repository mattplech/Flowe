// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Users;

/// <summary>
/// The name shown throughout the UI. Diacritics, spaces and punctuation are allowed, but not
/// characters that are invisible or reorder the text around them (requirements §6.1).
/// </summary>
public sealed record DisplayName
{
    public const int MinLength = 1;
    public const int MaxLength = 64;

    private DisplayName(string value) => Value = value;

    public string Value { get; }

    public static DomainError? Check(string? value)
    {
        var normalized = Text.Normalize(value ?? "");
        return Text.CheckLength(normalized, MinLength, MaxLength) ?? Text.CheckSingleLine(normalized);
    }

    /// <summary>Creates a display name from a value that has passed <see cref="Check"/>.</summary>
    public static DisplayName Create(string value) =>
        Check(value) is { } error
            ? throw new ArgumentException($"Not a valid display name: {error.Message}", nameof(value))
            : new DisplayName(Text.Normalize(value));

    public override string ToString() => Value;
}
