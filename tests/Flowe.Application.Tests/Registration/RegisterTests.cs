// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Results;
using Flowe.Application.Invites;
using Flowe.Application.Registration;
using Flowe.Application.Registration.Register;
using Flowe.Application.Tests.Fakes;
using Flowe.Application.Users;
using Flowe.Domain.Invites;
using Flowe.Domain.Users;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Contracts = Flowe.Application.Common.Contracts;

namespace Flowe.Application.Tests.Registration;

/// <summary>Requirements §6.3: invite-only or open registration, and single-use invite links.</summary>
public sealed class RegisterTests
{
    private static readonly Register Valid = new("lena", "Lena Fischer", "correct horse battery", "Europe/Berlin", "invite-token");

    private readonly IInviteLinkRepository _inviteLinks = Substitute.For<IInviteLinkRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IAccountCredentials _credentials = Substitute.For<IAccountCredentials>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly InviteLink _link =
        InviteLink.Create(Guid.NewGuid(), TestData.SuperAdmin(), "hash(invite-token)", InviteLinkExpiry.Default, TestData.Now);

    public RegisterTests()
    {
        _credentials.HashPasswordAsync(Valid.Password, Arg.Any<CancellationToken>()).Returns("password-hash");
        _inviteLinks.GetForUseAsync("hash(invite-token)", Arg.Any<CancellationToken>()).Returns(_link);
    }

    [Fact]
    public async Task Creates_a_user_with_the_User_role_and_uses_up_the_invite_link()
    {
        var result = await Handler(RegistrationMode.InviteOnly).HandleAsync(Valid, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        _users.Received(1).Add(Arg.Is<User>(user =>
            user.Username.Value == "lena" && user.SystemRole == SystemRole.User && user.TimeZone.Value == "Europe/Berlin"));
        _credentials.Received(1).AddAccount(Arg.Any<Guid>(), "password-hash");
        _link.UsedAt.ShouldBe(TestData.Now);
        await _unitOfWork.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task The_regional_formats_the_browser_detected_become_the_users_settings()
    {
        var withFormats = Valid with
        {
            DateFormat = Contracts.DateFormat.DayMonthYearDotted,
            TimeFormat = Contracts.TimeFormat.TwentyFourHour,
            FirstDayOfWeek = Contracts.FirstDayOfWeek.Sunday,
        };

        var expected = UserPreferences.Default with { DateFormat = DateFormat.DayMonthYearDotted, FirstDayOfWeek = FirstDayOfWeek.Sunday };

        await Handler(RegistrationMode.InviteOnly).HandleAsync(withFormats, TestContext.Current.CancellationToken);

        _users.Received(1).Add(Arg.Is<User>(user => user.Preferences == expected));
    }

    [Fact]
    public async Task Without_detected_formats_the_defaults_apply()
    {
        await Handler(RegistrationMode.InviteOnly).HandleAsync(Valid, TestContext.Current.CancellationToken);

        _users.Received(1).Add(Arg.Is<User>(user => user.Preferences == UserPreferences.Default));
    }

    [Fact]
    public async Task Invite_only_registration_without_a_link_is_refused_before_hashing()
    {
        var result = await Handler(RegistrationMode.InviteOnly).HandleAsync(Valid with { InviteToken = null }, TestContext.Current.CancellationToken);

        result.Error.ShouldBe(Errors.RegistrationByInvitationOnly);
        await _credentials.DidNotReceiveWithAnyArgs().HashPasswordAsync(default!, Arg.Any<CancellationToken>());
    }

    [Theory]
    [InlineData("unknown-token")]
    [InlineData("expired")]
    [InlineData("used")]
    public async Task Unusable_links_all_get_the_same_answer(string kind)
    {
        var token = kind == "unknown-token" ? kind : "invite-token";
        if (kind == "used")
        {
            _link.Use(TestData.RegisteredUser("tom"), TestData.Now);
        }

        var clock = kind == "expired" ? TestData.Now.AddDays(8) : TestData.Now;
        var result = await Handler(RegistrationMode.InviteOnly, clock).HandleAsync(Valid with { InviteToken = token }, TestContext.Current.CancellationToken);

        result.Error.ShouldBe(Errors.RegistrationByInvitationOnly);
        _users.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task Open_registration_needs_no_link()
    {
        var result = await Handler(RegistrationMode.Open).HandleAsync(Valid with { InviteToken = null }, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        _users.Received(1).Add(Arg.Any<User>());
        _link.UsedAt.ShouldBeNull();
    }

    [Fact]
    public async Task A_taken_username_is_reported_on_its_field()
    {
        _users.FindBySignInNameAsync("lena", Arg.Any<CancellationToken>()).Returns(TestData.RegisteredUser());

        var result = await Handler(RegistrationMode.InviteOnly).HandleAsync(Valid, TestContext.Current.CancellationToken);

        result.Error.ShouldBe(Errors.UsernameTaken);
        result.Error.FieldErrors!["username"].Single().Code.ShouldBe("taken");
        _link.UsedAt.ShouldBeNull();
    }

    private RegisterHandler Handler(RegistrationMode mode, DateTimeOffset? now = null) => new(
        new RegistrationSettings(mode),
        _inviteLinks,
        _users,
        _credentials,
        new FakeSecrets(),
        _unitOfWork,
        new FakeTimeProvider(now ?? TestData.Now));
}
