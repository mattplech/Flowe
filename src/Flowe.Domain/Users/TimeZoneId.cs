// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Users;

/// <summary>An IANA time zone such as <c>Europe/Prague</c>, in which a user sees times (ADR 0021).</summary>
public sealed record TimeZoneId
{
    public const int MaxLength = 64;

    public static DomainError Unknown { get; } = new("unknown_time_zone", "Not a known IANA time zone, such as Europe/Prague.");

    private TimeZoneId(string value) => Value = value;

    public string Value { get; }

    public static DomainError? Check(string? value)
    {
        var trimmed = value?.Trim() ?? "";
        if (Text.CheckLength(trimmed, 1, MaxLength) is { } lengthError)
        {
            return lengthError;
        }

        // Windows zone names such as "Central Europe Standard Time" resolve too, but aren't IANA IDs.
        return TimeZoneInfo.TryFindSystemTimeZoneById(trimmed, out var zone) && zone.HasIanaId ? null : Unknown;
    }

    /// <summary>Creates a time zone from a value that has passed <see cref="Check"/>.</summary>
    public static TimeZoneId Create(string value) =>
        Check(value) is { } error
            ? throw new ArgumentException($"Not a valid time zone: {error.Message}", nameof(value))
            : new TimeZoneId(value.Trim());

    public override string ToString() => Value;
}
