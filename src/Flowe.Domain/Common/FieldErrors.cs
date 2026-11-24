// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;

namespace Flowe.Domain.Common;

/// <summary>
/// The codes of field rules, shared by every field. The API lists them per field, so a client can
/// tell which rule a value broke (requirements §5.5).
/// </summary>
public static class FieldErrors
{
    public static DomainError Required { get; } = new("required", "Required.");

    public static DomainError InvalidCharacters { get; } =
        new("invalid_characters", "Contains characters that aren't allowed.");

    public static DomainError TooShort(int minLength) =>
        new("too_short", string.Create(CultureInfo.InvariantCulture, $"At least {minLength} characters."));

    public static DomainError TooLong(int maxLength) =>
        new("too_long", string.Create(CultureInfo.InvariantCulture, $"At most {maxLength} characters."));
}
