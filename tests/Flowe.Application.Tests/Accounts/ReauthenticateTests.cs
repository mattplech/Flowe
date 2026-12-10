// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Accounts.Reauthenticate;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Tests.Fakes;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Flowe.Application.Tests.Accounts;

/// <summary>Requirements §6.4: the password confirms the user's identity again, on the current session.</summary>
public sealed class ReauthenticateTests
{
    private readonly ActorContext _actorContext = new();
    private readonly ISessionRepository _sessions = Substitute.For<ISessionRepository>();
    private readonly IAccountCredentials _credentials = Substitute.For<IAccountCredentials>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FakeTimeProvider _clock = new(TestData.Now.AddHours(1));

    [Fact]
    public async Task The_right_password_records_the_time_on_the_session()
    {
        var (handler, session) = Arrange(passwordMatches: true);

        var result = await handler.HandleAsync(new Reauthenticate("correct horse battery"), TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        session.ReauthenticatedAt.ShouldBe(TestData.Now.AddHours(1));
        await _unitOfWork.Received(1).CommitAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task A_wrong_password_is_reported_on_its_field_and_changes_nothing()
    {
        var (handler, session) = Arrange(passwordMatches: false);

        var result = await handler.HandleAsync(new Reauthenticate("wrong"), TestContext.Current.CancellationToken);

        result.Error.FieldErrors!["password"].ShouldBe([ReauthenticateHandler.WrongPassword]);
        session.ReauthenticatedAt.ShouldBe(TestData.Now);
        await _unitOfWork.DidNotReceiveWithAnyArgs().CommitAsync(Arg.Any<CancellationToken>());
    }

    private (ReauthenticateHandler Handler, Domain.Sessions.Session Session) Arrange(bool passwordMatches)
    {
        var user = TestData.SuperAdmin();
        var session = TestData.SessionOf(user, TestData.Now);
        _actorContext.Set(Actor.BrowserSession(user.Id, session.Id, session.ReauthenticatedAt, "UTC"));
        _sessions.FindAsync(session.Id, Arg.Any<CancellationToken>()).Returns(session);
        _credentials.VerifyPasswordAsync(user.Id, Arg.Any<string>(), Arg.Any<CancellationToken>()).Returns(passwordMatches);
        return (new ReauthenticateHandler(_actorContext, _sessions, _credentials, _unitOfWork, _clock), session);
    }
}
