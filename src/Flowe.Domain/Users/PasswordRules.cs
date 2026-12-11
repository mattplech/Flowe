// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Users;

/// <summary>
/// The password policy (requirements §6.1): length only, no composition rules, and never the
/// username. Passwords that are too easy to guess are refused too; the strength estimate lives in
/// Infrastructure (ADR 0036). Passwords are never trimmed or normalized: what the user typed is
/// what is hashed.
/// </summary>
public static class PasswordRules
{
    public const int MinLength = 12;
    public const int MaxLength = 128;

    public static DomainError ContainsUsername { get; } =
        new("contains_username", "Must not contain the username.");

    public static DomainError TooWeak { get; } =
        new("too_weak", "This password is too easy to guess. Choose another.");

    public static DomainError? Check(string? password, string? username)
    {
        if (string.IsNullOrEmpty(password))
        {
            return FieldErrors.Required;
        }

        if (Text.CheckWellFormed(password) is { } error)
        {
            return error;
        }

        var length = Text.Length(password);
        if (length < MinLength)
        {
            return FieldErrors.TooShort(MinLength);
        }

        if (length > MaxLength)
        {
            return FieldErrors.TooLong(MaxLength);
        }

        // Usernames are case-insensitive, so "John" is found in "my-john-password" too.
        var trimmedUsername = username?.Trim();
        return !string.IsNullOrEmpty(trimmedUsername)
            && password.Contains(trimmedUsername, StringComparison.OrdinalIgnoreCase)
                ? ContainsUsername
                : null;
    }
}
