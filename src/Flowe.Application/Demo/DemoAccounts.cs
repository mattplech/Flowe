// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Demo;

/// <summary>
/// The demo accounts of demo mode (requirements §4.6). The README lists them, and the app logs them
/// at every start in demo mode; the server never sends them to the browser.
/// </summary>
public static class DemoAccounts
{
    /// <summary>
    /// Every demo account's password. It is published, which is why demo mode runs only on a
    /// loopback address (ADR 0046).
    /// </summary>
    public const string Password = "flowe-demo-board";

    /// <summary>The Super Admin, who completes setup.</summary>
    public static DemoAccount John { get; } = new("john", "John Carter", "Europe/London");

    public static DemoAccount James { get; } = new("james", "James Wilson", "Europe/London");

    public static DemoAccount Priya { get; } = new("priya", "Priya Sharma", "Asia/Kolkata");

    public static DemoAccount Oliver { get; } = new("oliver", "Oliver Bennett", "Europe/London");

    public static DemoAccount Lena { get; } = new("lena", "Lena Fischer", "Europe/Berlin");

    /// <summary>The Super Admin first, then the users who register with the Super Admin's invite links.</summary>
    public static IReadOnlyList<DemoAccount> All { get; } = [John, James, Priya, Oliver, Lena];

    /// <summary>The accounts as the log lists them.</summary>
    public static string Summary { get; } =
        $"{John.Username} (Super Admin), {string.Join(", ", All.Skip(1).Select(account => account.Username))}";
}

/// <summary>A demo account: its username, display name and IANA time zone.</summary>
public sealed record DemoAccount(string Username, string DisplayName, string TimeZone);
