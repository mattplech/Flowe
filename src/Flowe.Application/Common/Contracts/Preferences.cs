// SPDX-License-Identifier: AGPL-3.0-or-later

using DomainUsers = Flowe.Domain.Users;

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A user's regional settings (requirements §13.3), as requests and results name them. The time
/// zone is an IANA ID such as <c>Europe/Prague</c>.
/// </summary>
public sealed record Preferences(
    string TimeZone,
    DateFormat DateFormat,
    TimeFormat TimeFormat,
    FirstDayOfWeek FirstDayOfWeek);

/// <summary>
/// How dates are written: Dec 8, 2026; 8 Dec 2026; 8. 12. 2026; 12/8/2026; 2026-12-08. The year is
/// left out for dates in the current year.
/// </summary>
public enum DateFormat
{
    MonthNameDayYear,
    DayMonthNameYear,
    DayMonthYearDotted,
    MonthDayYearSlashed,
    Iso,
}

/// <summary>The 24-hour clock (14:30) or the 12-hour one (2:30 PM).</summary>
public enum TimeFormat
{
    TwentyFourHour,
    TwelveHour,
}

/// <summary>The day weeks start on: Monday or Sunday.</summary>
public enum FirstDayOfWeek
{
    Monday,
    Sunday,
}

/// <summary>Converts between the contract's preferences and Domain's, whose enums have the same members.</summary>
public static class PreferenceMapping
{
    public static Preferences ToContract(this DomainUsers.UserPreferences preferences, DomainUsers.TimeZoneId timeZone) =>
        new(
            timeZone.Value,
            preferences.DateFormat.ToContract(),
            preferences.TimeFormat.ToContract(),
            preferences.FirstDayOfWeek.ToContract());

    public static DomainUsers.DateFormat ToDomain(this DateFormat format) => Map<DateFormat, DomainUsers.DateFormat>(format);

    public static DomainUsers.TimeFormat ToDomain(this TimeFormat format) => Map<TimeFormat, DomainUsers.TimeFormat>(format);

    public static DomainUsers.FirstDayOfWeek ToDomain(this FirstDayOfWeek day) => Map<FirstDayOfWeek, DomainUsers.FirstDayOfWeek>(day);

    public static DateFormat ToContract(this DomainUsers.DateFormat format) => Map<DomainUsers.DateFormat, DateFormat>(format);

    public static TimeFormat ToContract(this DomainUsers.TimeFormat format) => Map<DomainUsers.TimeFormat, TimeFormat>(format);

    public static FirstDayOfWeek ToContract(this DomainUsers.FirstDayOfWeek day) => Map<DomainUsers.FirstDayOfWeek, FirstDayOfWeek>(day);

    private static TTo Map<TFrom, TTo>(TFrom value)
        where TFrom : struct, Enum
        where TTo : struct, Enum =>
        Enum.Parse<TTo>(value.ToString());
}
