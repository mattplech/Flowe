// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Domain.Sessions;

namespace Flowe.Domain.Tests.Sessions;

/// <summary>ADR 0010: sessions end 30 days after sign-in, however active they are.</summary>
public sealed class SessionTests
{
    [Fact]
    public void Signing_in_starts_a_30_day_session_and_counts_as_reauthentication()
    {
        var user = TestData.SuperAdmin();

        var session = Start(user);

        session.ExpiresAt.ShouldBe(TestData.Now.AddDays(30));
        session.ReauthenticatedAt.ShouldBe(TestData.Now);
        session.LastActivityAt.ShouldBe(TestData.Now);
        session.PullEvents().ShouldBe([new UserSignedIn(user.Id, session.Id)]);
    }

    [Fact]
    public void Re_authenticating_records_the_time_which_counts_for_15_minutes()
    {
        var session = Start(TestData.SuperAdmin());
        var later = TestData.Now.AddHours(2);

        session.Reauthenticate(later);

        session.ReauthenticatedAt.ShouldBe(later);
        Session.IsRecentReauthentication(later, later.AddMinutes(15).AddTicks(-1)).ShouldBeTrue();
        Session.IsRecentReauthentication(later, later.AddMinutes(15)).ShouldBeFalse();
    }

    [Fact]
    public void Is_valid_until_it_expires_however_active_it_is()
    {
        var session = Start(TestData.SuperAdmin());

        session.IsValidAt(TestData.Now.AddDays(30).AddTicks(-1)).ShouldBeTrue();
        session.IsValidAt(TestData.Now.AddDays(30)).ShouldBeFalse();
    }

    [Fact]
    public void Is_invalid_once_revoked_and_keeps_the_first_revocation_time()
    {
        var session = Start(TestData.SuperAdmin());

        session.Revoke(TestData.Now.AddHours(1));
        session.Revoke(TestData.Now.AddHours(2));

        session.IsValidAt(TestData.Now.AddHours(1)).ShouldBeFalse();
        session.RevokedAt.ShouldBe(TestData.Now.AddHours(1));
    }

    [Fact]
    public void Last_activity_is_outdated_after_a_minute()
    {
        var session = Start(TestData.SuperAdmin());

        session.IsActivityOutdatedAt(TestData.Now.AddSeconds(59)).ShouldBeFalse();
        session.IsActivityOutdatedAt(TestData.Now.AddMinutes(1)).ShouldBeTrue();
    }

    [Fact]
    public void Long_device_descriptions_are_cut() =>
        Start(TestData.SuperAdmin(), new string('x', 500)).DeviceDescription.Length.ShouldBe(Session.DeviceDescriptionMaxLength);

    private static Session Start(Domain.Users.User user, string device = "Firefox on Windows") =>
        Session.Start(Guid.CreateVersion7(TestData.Now), user, "token-hash", "csrf-token", IPAddress.Loopback, device, TestData.Now);
}
