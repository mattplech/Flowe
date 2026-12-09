// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Application.Common.Actors;
using Flowe.Domain.Sessions;
using Flowe.Domain.Settings;
using Flowe.Domain.Users;

namespace Flowe.Application.Tests.Fakes;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 11, 23, 9, 30, 0, TimeSpan.Zero);

    public static User SuperAdmin(string username = "jana") => User.CreateFirstSuperAdmin(
        Guid.CreateVersion7(Now),
        Username.Create(username),
        DisplayName.Create("Jana Nováková"),
        TimeZoneId.Create("Europe/Prague"),
        UserPreferences.Default,
        Now);

    /// <summary>A user who registered while registration was open, with the User role.</summary>
    public static User RegisteredUser(string username = "lena") => User.Register(
        Guid.CreateVersion7(Now),
        Username.Create(username),
        DisplayName.Create("Lena Fischer"),
        TimeZoneId.Create("Europe/Berlin"),
        UserPreferences.Default,
        inviteLink: null,
        Now);

    public static Session SessionOf(User user, DateTimeOffset startedAt) =>
        Session.Start(Guid.CreateVersion7(startedAt), user, "hash(token-1)", "csrf-1", IPAddress.Loopback, "Firefox on Windows", startedAt);

    public static Actor BrowserActor(User user) => Actor.BrowserSession(user.Id, Guid.NewGuid(), Now, user.TimeZone.Value);

    /// <summary>The one row is created by a migration and loaded by EF Core, never constructed by code.</summary>
    public static SystemSettings NewSystemSettings() =>
        (SystemSettings)Activator.CreateInstance(typeof(SystemSettings), nonPublic: true)!;
}
