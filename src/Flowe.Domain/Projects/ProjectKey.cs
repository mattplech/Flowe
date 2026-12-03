// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Projects;

/// <summary>
/// The short code of a project, such as <c>WEB</c>: 2–7 uppercase ASCII letters and digits with at
/// least one letter, unique across the app and never reused (requirements §7.1). Input is converted
/// to uppercase. Task keys are the project key and a number, such as <c>WEB-42</c>.
/// </summary>
public sealed record ProjectKey
{
    public const int MinLength = 2;
    public const int MaxLength = 7;

    public static DomainError InvalidCharacters { get; } =
        new("invalid_characters", "Only the letters A–Z and the digits 0–9.");

    public static DomainError NoLetter { get; } = new("no_letter", "At least one letter.");

    private ProjectKey(string value) => Value = value;

    public string Value { get; }

    /// <summary>The stored form of any entered key, valid or not: trimmed and in uppercase.</summary>
    public static string Normalize(string? value) => (value ?? "").Trim().ToUpperInvariant();

    public static DomainError? Check(string? value)
    {
        var normalized = Normalize(value);
        if (Text.CheckLength(normalized, MinLength, MaxLength) is { } lengthError)
        {
            return lengthError;
        }

        if (!normalized.All(character => char.IsAsciiLetterUpper(character) || char.IsAsciiDigit(character)))
        {
            return InvalidCharacters;
        }

        return normalized.Any(char.IsAsciiLetterUpper) ? null : NoLetter;
    }

    public static bool IsValid(string? value) => Check(value) is null;

    /// <summary>Creates a project key from a value that has passed <see cref="Check"/>, in uppercase.</summary>
    public static ProjectKey Create(string value) =>
        Check(value) is { } error
            ? throw new ArgumentException($"Not a valid project key: {error.Message}", nameof(value))
            : new ProjectKey(Normalize(value));

    public override string ToString() => Value;
}
