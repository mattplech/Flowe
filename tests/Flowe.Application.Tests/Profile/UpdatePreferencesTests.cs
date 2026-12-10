// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Contracts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Profile.UpdatePreferences;
using Flowe.Application.Profile.UpdateProfile;
using Flowe.Application.Tests.Fakes;
using Flowe.Application.Users;
using Flowe.Domain.Users;
using NSubstitute;
using Contracts = Flowe.Application.Common.Contracts;
using DomainUsers = Flowe.Domain.Users;

namespace Flowe.Application.Tests.Profile;

/// <summary>Requirements §13.3: regional settings that apply at once.</summary>
public sealed class UpdatePreferencesTests
{
    private readonly User _user = TestData.RegisteredUser();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUserReader _userReader = Substitute.For<IUserReader>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IActorContext _actors = Substitute.For<IActorContext>();

    public UpdatePreferencesTests()
    {
        _users.FindAsync(_user.Id, Arg.Any<CancellationToken>()).Returns(_user);
        _actors.Actor.Returns(TestData.BrowserActor(_user));
        _userReader.FindCurrentUserAsync(_user.Id, Arg.Any<CancellationToken>())
            .Returns(new CurrentUser(_user.Id, "lena", "Lena Fischer", [], null, UserPreferences.Default.ToContract(_user.TimeZone)));
    }

    [Fact]
    public async Task Fields_left_out_stay_as_they_are()
    {
        var handler = new UpdatePreferencesHandler(_actors, _users, _userReader, _unitOfWork);

        await handler.HandleAsync(
            new UpdatePreferences(DateFormat: Contracts.DateFormat.Iso, TimeFormat: Contracts.TimeFormat.TwelveHour),
            TestContext.Current.CancellationToken);

        _user.Preferences.ShouldBe(UserPreferences.Default with { DateFormat = DomainUsers.DateFormat.Iso, TimeFormat = DomainUsers.TimeFormat.TwelveHour });
        _user.TimeZone.Value.ShouldBe("Europe/Berlin");
        await _unitOfWork.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Every_setting_can_change_at_once()
    {
        var handler = new UpdatePreferencesHandler(_actors, _users, _userReader, _unitOfWork);

        await handler.HandleAsync(
            new UpdatePreferences(
                "Asia/Tokyo",
                Contracts.DateFormat.Iso,
                Contracts.TimeFormat.TwelveHour,
                Contracts.FirstDayOfWeek.Sunday),
            TestContext.Current.CancellationToken);

        _user.Preferences.ShouldBe(new UserPreferences(
            DomainUsers.DateFormat.Iso,
            DomainUsers.TimeFormat.TwelveHour,
            DomainUsers.FirstDayOfWeek.Sunday));
        _user.TimeZone.Value.ShouldBe("Asia/Tokyo");
    }

    [Fact]
    public void An_unknown_time_zone_is_refused() =>
        new UpdatePreferencesValidator().Validate(new UpdatePreferences(TimeZone: "Mars/Olympus_Mons"))
            .Errors.Single().ErrorCode.ShouldBe("unknown_time_zone");

    [Fact]
    public async Task The_display_name_changes_and_the_username_stays()
    {
        var handler = new UpdateProfileHandler(_actors, _users, _userReader, _unitOfWork);

        await handler.HandleAsync(new UpdateProfile("  Lena Weber "), TestContext.Current.CancellationToken);

        _user.DisplayName.Value.ShouldBe("Lena Weber");
        _user.Username.Value.ShouldBe("lena");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_display_name_is_refused(string displayName) =>
        new UpdateProfileValidator().Validate(new UpdateProfile(displayName)).IsValid.ShouldBeFalse();
}
