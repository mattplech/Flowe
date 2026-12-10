// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Domain.Tests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 11, 23, 9, 30, 0, TimeSpan.Zero);

    public static User SuperAdmin() => User.CreateFirstSuperAdmin(
        Guid.CreateVersion7(Now),
        Username.Create("jana"),
        DisplayName.Create("Jana Nováková"),
        TimeZoneId.Create("Europe/Prague"),
        UserPreferences.Default,
        Now);

    public static User RegisteredUser(string username = "lena") => User.Register(
        Guid.CreateVersion7(Now),
        Username.Create(username),
        DisplayName.Create("Lena Fischer"),
        TimeZoneId.Create("Europe/Berlin"),
        UserPreferences.Default,
        inviteLink: null,
        Now);
}
