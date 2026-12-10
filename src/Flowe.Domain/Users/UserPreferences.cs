// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Domain.Users;

/// <summary>
/// A user's regional settings (requirements §13.3), stored on the server so they follow the user to
/// every device. The time zone is the user's own property, because the server works with it too
/// (ADR 0021). The appearance settings belong to each device and never reach the server.
/// </summary>
public sealed record UserPreferences(
    DateFormat DateFormat,
    TimeFormat TimeFormat,
    FirstDayOfWeek FirstDayOfWeek)
{
    /// <summary>
    /// For accounts whose browser told nothing better: "Dec 8, 2026", the 24-hour clock and weeks
    /// that start on Monday.
    /// </summary>
    public static UserPreferences Default { get; } = new(
        DateFormat.MonthNameDayYear,
        TimeFormat.TwentyFourHour,
        FirstDayOfWeek.Monday);

    /// <summary>The defaults, with the regional formats the browser detected at registration or setup.</summary>
    public static UserPreferences WithRegional(DateFormat? dateFormat, TimeFormat? timeFormat, FirstDayOfWeek? firstDayOfWeek) =>
        Default with
        {
            DateFormat = dateFormat ?? Default.DateFormat,
            TimeFormat = timeFormat ?? Default.TimeFormat,
            FirstDayOfWeek = firstDayOfWeek ?? Default.FirstDayOfWeek,
        };
}

/// <summary>How dates are written (requirements §13.3). The year is left out for dates in the current year.</summary>
public enum DateFormat
{
    /// <summary>Dec 8, 2026</summary>
    MonthNameDayYear,

    /// <summary>8 Dec 2026</summary>
    DayMonthNameYear,

    /// <summary>8. 12. 2026</summary>
    DayMonthYearDotted,

    /// <summary>12/8/2026</summary>
    MonthDayYearSlashed,

    /// <summary>2026-12-08</summary>
    Iso,
}

/// <summary>The 24-hour clock (14:30) or the 12-hour one (2:30 PM).</summary>
public enum TimeFormat
{
    TwentyFourHour,
    TwelveHour,
}

/// <summary>The day weeks start on in calendars and date pickers: Monday or Sunday.</summary>
public enum FirstDayOfWeek
{
    Monday,
    Sunday,
}
