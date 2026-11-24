// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Users;

/// <summary>
/// The name a user signs in with: 3–32 ASCII letters and digits, unique regardless of letter case
/// (requirements §6.1).
/// </summary>
public sealed record Username
{
    public const int MinLength = 3;
    public const int MaxLength = 32;

    public static DomainError InvalidCharacters { get; } =
        new("invalid_characters", "Only the letters A–Z and the digits 0–9.");

    private Username(string value) => Value = value;

    public string Value { get; }

    /// <summary>The form that makes usernames unique regardless of letter case.</summary>
    public string Normalized => Normalize(Value);

    /// <summary>The unique form of any entered name, valid or not, for looking it up.</summary>
    public static string Normalize(string value) => value.Trim().ToLowerInvariant();

    public static DomainError? Check(string? value)
    {
        var trimmed = value?.Trim() ?? "";
        if (Text.CheckLength(trimmed, MinLength, MaxLength) is { } lengthError)
        {
            return lengthError;
        }

        return trimmed.All(char.IsAsciiLetterOrDigit) ? null : InvalidCharacters;
    }

    /// <summary>Creates a username from a value that has passed <see cref="Check"/>.</summary>
    public static Username Create(string value) =>
        Check(value) is { } error
            ? throw new ArgumentException($"Not a valid username: {error.Message}", nameof(value))
            : new Username(value.Trim());

    public override string ToString() => Value;
}
