// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Text;

namespace Flowe.Domain.Common;

/// <summary>The rules every text field shares (architecture: Domain model, Limits).</summary>
public static class Text
{
    /// <summary>Zero-width joiner and non-joiner: emoji sequences and scripts such as Persian need them.</summary>
    private static readonly Rune[] AllowedFormatCharacters = [new(0x200C), new(0x200D)];

    /// <summary>
    /// Trims and normalizes to Unicode NFC, as every text field is stored. Text that isn't valid
    /// UTF-16 is returned unchanged, for <see cref="CheckWellFormed"/> to refuse.
    /// </summary>
    public static string Normalize(string value) =>
        IsWellFormed(value) ? value.Trim().Normalize(NormalizationForm.FormC) : value;

    /// <summary>
    /// The length as PostgreSQL counts it: Unicode characters, not UTF-16 code units, so an emoji
    /// outside the Basic Multilingual Plane counts once, as it does in the database's column limit.
    /// </summary>
    public static int Length(string value) => value.EnumerateRunes().Count();

    public static DomainError? CheckLength(string value, int minLength, int maxLength)
    {
        if (value.Length == 0)
        {
            return FieldErrors.Required;
        }

        var length = Length(value);
        return length < minLength ? FieldErrors.TooShort(minLength)
            : length > maxLength ? FieldErrors.TooLong(maxLength)
            : null;
    }

    public static DomainError? CheckWellFormed(string value) =>
        IsWellFormed(value) ? null : FieldErrors.InvalidCharacters;

    /// <summary>
    /// Single-line fields such as names refuse characters that are invisible or change how the
    /// text around them is displayed: control characters, and format characters such as direction
    /// controls and zero-width spaces, except the joiners (architecture: Domain model, Limits).
    /// </summary>
    public static DomainError? CheckSingleLine(string value)
    {
        if (!IsWellFormed(value))
        {
            return FieldErrors.InvalidCharacters;
        }

        foreach (var rune in value.EnumerateRunes())
        {
            var category = Rune.GetUnicodeCategory(rune);
            if (category == UnicodeCategory.Control
                || (category == UnicodeCategory.Format && !AllowedFormatCharacters.Contains(rune)))
            {
                return FieldErrors.InvalidCharacters;
            }
        }

        return null;
    }

    /// <summary>False for text with unpaired surrogates, which no Unicode character can produce.</summary>
    private static bool IsWellFormed(string value)
    {
        var remaining = value.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out _, out var consumed) != System.Buffers.OperationStatus.Done)
            {
                return false;
            }

            remaining = remaining[consumed..];
        }

        return true;
    }
}
