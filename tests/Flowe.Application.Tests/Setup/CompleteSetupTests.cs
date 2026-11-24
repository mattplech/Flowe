// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Results;
using Flowe.Application.Setup;
using Flowe.Application.Setup.CompleteSetup;
using Flowe.Application.Tests.Fakes;
using Flowe.Application.Users;
using Flowe.Domain.Settings;
using Flowe.Domain.Users;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Flowe.Application.Tests.Setup;

public sealed class CompleteSetupTests
{
    private static readonly CompleteSetup Valid = new(FakeSecrets.SetupCode, "jana", "Jana Nováková", "correct horse battery", "Europe/Prague");

    private readonly SetupMode _setupMode = new(new FakeSecrets());
    private readonly SystemSettings _settings = TestData.NewSystemSettings();
    private readonly ISystemSettingsRepository _settingsRepository = Substitute.For<ISystemSettingsRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IAccountCredentials _credentials = Substitute.For<IAccountCredentials>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CompleteSetupHandler _handler;

    public CompleteSetupTests()
    {
        _settingsRepository.GetForSetupAsync(Arg.Any<CancellationToken>()).Returns(_settings);
        _credentials.HashPasswordAsync(Valid.Password, Arg.Any<CancellationToken>()).Returns("password-hash");
        _handler = new CompleteSetupHandler(
            _setupMode, _settingsRepository, _users, _credentials, _unitOfWork, new FakeTimeProvider(TestData.Now));
    }

    [Fact]
    public async Task Creates_the_first_user_as_Super_Admin_with_the_password()
    {
        _setupMode.Enter();

        var result = await _handler.HandleAsync(Valid, TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        _users.Received(1).Add(Arg.Is<User>(user =>
            user.Username.Value == "jana" && user.SystemRole == SystemRole.SuperAdmin && user.TimeZone.Value == "Europe/Prague"));
        _credentials.Received(1).AddAccount(Arg.Any<Guid>(), "password-hash");
        _settings.SetupCompletedAt.ShouldBe(TestData.Now);
        await _unitOfWork.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Refuses_a_wrong_setup_code_before_hashing_or_locking_anything()
    {
        _setupMode.Enter();

        var result = await _handler.HandleAsync(Valid with { SetupCode = "AAAA-AAAA-AAAA" }, TestContext.Current.CancellationToken);

        result.Error.FieldErrors!["setupCode"].ShouldBe([CompleteSetupHandler.WrongSetupCode]);
        await _credentials.DidNotReceiveWithAnyArgs().HashPasswordAsync(default!, Arg.Any<CancellationToken>());
        await _settingsRepository.DidNotReceiveWithAnyArgs().GetForSetupAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Refuses_once_setup_mode_has_ended()
    {
        var result = await _handler.HandleAsync(Valid, TestContext.Current.CancellationToken);

        result.Error.ShouldBe(Errors.SetupAlreadyCompleted);
    }

    [Fact]
    public async Task Refuses_when_another_setup_completed_while_this_one_waited_for_the_lock()
    {
        _setupMode.Enter();
        _settings.CompleteSetup(TestData.SuperAdmin("petr"), TestData.Now.AddSeconds(-1));

        var result = await _handler.HandleAsync(Valid, TestContext.Current.CancellationToken);

        result.Error.Code.ShouldBe(Errors.SetupAlreadyCompleted.Code);
        _users.DidNotReceiveWithAnyArgs().Add(default!);
        await _unitOfWork.DidNotReceiveWithAnyArgs().CommitAsync(Arg.Any<CancellationToken>());
    }
}
