// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Application.Accounts;
using Flowe.Application.Accounts.SignIn;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.Results;
using Flowe.Application.Tests.Fakes;
using Flowe.Application.Users;
using Flowe.Domain.Sessions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Flowe.Application.Tests.Accounts;

/// <summary>Requirements §6.4: generic errors, and the same work for unknown usernames as for known ones.</summary>
public sealed class SignInTests
{
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly ISessionRepository _sessions = Substitute.For<ISessionRepository>();
    private readonly IAccountCredentials _credentials = Substitute.For<IAccountCredentials>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IRequestContext _requestContext = Substitute.For<IRequestContext>();
    private readonly SignInHandler _handler;

    public SignInTests()
    {
        var devices = Substitute.For<IDeviceDescriber>();
        devices.Describe(Arg.Any<string?>()).Returns("Firefox on Windows");
        _requestContext.IpAddress.Returns(IPAddress.Parse("192.0.2.10"));
        _handler = new SignInHandler(
            _users, _sessions, _credentials, new FakeSecrets(), devices, _requestContext, _unitOfWork, new FakeTimeProvider(TestData.Now));
    }

    [Fact]
    public async Task A_correct_password_starts_a_session_whose_token_is_stored_only_as_a_hash()
    {
        var jana = TestData.SuperAdmin();
        _users.FindBySignInNameAsync("jana", Arg.Any<CancellationToken>()).Returns(jana);
        _credentials.VerifyPasswordAsync(jana.Id, "correct horse battery", Arg.Any<CancellationToken>()).Returns(true);

        var result = await _handler.HandleAsync(new SignIn("jana", "correct horse battery"), TestContext.Current.CancellationToken);

        result.Value.ShouldBe(new SignedIn("token-1", TestData.Now.AddDays(30)));
        _sessions.Received(1).Add(Arg.Is<Session>(session =>
            session.UserId == jana.Id
            && session.TokenHash == "hash(token-1)"
            && session.CsrfToken == "token-2"
            && Equals(session.IpAddress, IPAddress.Parse("192.0.2.10"))));
        await _unitOfWork.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_wrong_password_gives_the_generic_error_and_is_recorded()
    {
        var jana = TestData.SuperAdmin();
        _users.FindBySignInNameAsync("jana", Arg.Any<CancellationToken>()).Returns(jana);

        var result = await _handler.HandleAsync(new SignIn("jana", "wrong password!"), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(Errors.SignInFailed);
        _unitOfWork.Received(1).Record(new SignInFailed(jana.Id, "jana"));
        await _unitOfWork.Received(1).CommitAsync(Arg.Any<CancellationToken>());
        _sessions.DidNotReceiveWithAnyArgs().Add(default!);
    }

    [Fact]
    public async Task An_unknown_username_checks_a_password_all_the_same_and_gives_the_same_error()
    {
        var result = await _handler.HandleAsync(new SignIn(" nobody ", "correct horse battery"), TestContext.Current.CancellationToken);

        result.Error.ShouldBe(Errors.SignInFailed);
        await _credentials.Received(1).VerifyPasswordAsync(null, "correct horse battery", Arg.Any<CancellationToken>());
        _unitOfWork.Received(1).Record(new SignInFailed(null, "nobody"));
    }
}
