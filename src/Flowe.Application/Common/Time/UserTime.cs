// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Time;

/// <summary>
/// The one conversion between UTC and a user's time zone (ADR 0021). Application works in UTC;
/// presentation code converts on the way out, and reads input without an offset in the user's zone.
/// </summary>
public static class UserTime
{
    /// <summary>The instant as the user's clock shows it, with the zone's offset at that instant.</summary>
    public static DateTimeOffset ToZone(DateTimeOffset instant, string timeZoneId) =>
        TimeZoneInfo.ConvertTime(instant, TimeZoneInfo.FindSystemTimeZoneById(timeZoneId));

    /// <summary>
    /// The instant a time on the user's clock stands for (architecture: Time and time zones). A time
    /// that doesn't exist, because clocks jump forward, moves to the first valid time after it; a time
    /// that occurs twice, because clocks fall back, is the earlier one.
    /// </summary>
    public static DateTimeOffset FromLocal(DateTime localTime, string timeZoneId)
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        var local = DateTime.SpecifyKind(localTime, DateTimeKind.Unspecified);

        if (zone.IsInvalidTime(local))
        {
            // Gaps start and end on whole minutes, so the first whole minute that exists ends it.
            local = new DateTime(local.Ticks - (local.Ticks % TimeSpan.TicksPerMinute), DateTimeKind.Unspecified);
            while (zone.IsInvalidTime(local))
            {
                local = local.AddMinutes(1);
            }
        }

        // The earlier of two instants has the larger offset: the one before clocks fall back.
        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return new DateTimeOffset(local, offset);
    }
}
