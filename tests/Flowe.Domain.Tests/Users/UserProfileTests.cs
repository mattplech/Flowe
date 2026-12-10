// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Domain.Tests.Users;

/// <summary>Requirements §6.1 and §13.3: the display name, the avatar and the personal settings.</summary>
public sealed class UserProfileTests
{
    [Fact]
    public void A_new_user_has_no_avatar_and_the_default_preferences()
    {
        var user = TestData.RegisteredUser();

        user.AvatarFileId.ShouldBeNull();
        user.AvatarThumbnailFileId.ShouldBeNull();
        user.Preferences.ShouldBe(UserPreferences.Default);
    }

    [Fact]
    public void The_defaults_are_the_designs_choices() =>
        UserPreferences.Default.ShouldBe(new UserPreferences(
            DateFormat.MonthNameDayYear,
            TimeFormat.TwentyFourHour,
            FirstDayOfWeek.Monday));

    [Fact]
    public void Regional_formats_the_browser_detected_replace_the_defaults_they_name()
    {
        var preferences = UserPreferences.WithRegional(DateFormat.DayMonthYearDotted, timeFormat: null, FirstDayOfWeek.Sunday);

        preferences.ShouldBe(UserPreferences.Default with { DateFormat = DateFormat.DayMonthYearDotted, FirstDayOfWeek = FirstDayOfWeek.Sunday });
    }

    [Fact]
    public void Changing_the_display_name_keeps_the_username()
    {
        var user = TestData.RegisteredUser();

        user.ChangeDisplayName(DisplayName.Create("Lena Weber"));

        user.DisplayName.Value.ShouldBe("Lena Weber");
        user.Username.Value.ShouldBe("lena");
    }

    [Fact]
    public void Preferences_and_the_time_zone_change_together()
    {
        var user = TestData.RegisteredUser();
        var american = UserPreferences.Default with { DateFormat = DateFormat.MonthDayYearSlashed, TimeFormat = TimeFormat.TwelveHour };

        user.ChangePreferences(american, TimeZoneId.Create("America/New_York"));

        user.Preferences.ShouldBe(american);
        user.TimeZone.Value.ShouldBe("America/New_York");
    }

    [Fact]
    public void A_new_avatar_hands_back_the_files_of_the_one_it_replaces()
    {
        var user = TestData.RegisteredUser();
        Guid[] first = [Guid.NewGuid(), Guid.NewGuid()];
        Guid[] second = [Guid.NewGuid(), Guid.NewGuid()];

        user.SetAvatar(first[0], first[1]).ShouldBeEmpty();
        user.SetAvatar(second[0], second[1]).ShouldBe(first);

        (user.AvatarFileId, user.AvatarThumbnailFileId).ShouldBe((second[0], second[1]));
    }

    [Fact]
    public void Removing_the_avatar_hands_back_its_files_and_leaves_none()
    {
        var user = TestData.RegisteredUser();
        var (large, small) = (Guid.NewGuid(), Guid.NewGuid());
        user.SetAvatar(large, small);

        user.RemoveAvatar().ShouldBe([large, small]);

        user.AvatarFileId.ShouldBeNull();
        user.AvatarThumbnailFileId.ShouldBeNull();
        user.RemoveAvatar().ShouldBeEmpty();
    }
}
