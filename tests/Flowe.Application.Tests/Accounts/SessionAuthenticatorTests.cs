// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Accounts.SessionAuthentication;
using Flowe.Application.Common.Actors;
using Flowe.Application.Tests.Fakes;
using Flowe.Domain.Sessions;
using Flowe.Domain.Users;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Flowe.Application.Tests.Accounts;

/// <summary>ADR 0010: every request checks the session again, and writes its last activity at most once a minute.</summary>
public sealed class SessionAuthenticatorTests
{
    private readonly ISessionRepository _sessions = Substitute.For<ISessionRepository>();
    private readonly FakeTimeProvider _clock = new(TestData.Now);
    private readonly User _jana = TestData.SuperAdmin();
    private readonly Session _session;
    private readonly SessionAuthenticator _authenticator;

    public SessionAuthenticatorTests()
    {
        _session = TestData.SessionOf(_jana, TestData.Now);
        _sessions.FindByTokenHashAsync("hash(token-1)", Arg.Any<CancellationToken>()).Returns((_session, _jana));
        _authenticator = new SessionAuthenticator(_sessions, new FakeSecrets(), _clock);
    }

    [Fact]
    public async Task A_valid_session_acts_for_its_user_in_the_browser()
    {
        var authenticated = await _authenticator.AuthenticateAsync("token-1", TestContext.Current.CancellationToken);

        authenticated.ShouldNotBeNull();
        authenticated.Actor.ShouldBe(Actor.BrowserSession(_jana.Id, _session.Id, TestData.Now, "Europe/Prague"));
        authenticated.CsrfToken.ShouldBe("csrf-1");
    }

    [Fact]
    public async Task An_unknown_token_authenticates_nobody() =>
        (await _authenticator.AuthenticateAsync("token-9", TestContext.Current.CancellationToken)).ShouldBeNull();

    [Fact]
    public async Task A_session_ends_30_days_after_sign_in()
    {
        _clock.Advance(Session.Lifetime);

        (await _authenticator.AuthenticateAsync("token-1", TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    [Fact]
    public async Task A_revoked_session_authenticates_nobody()
    {
        _session.Revoke(TestData.Now);

        (await _authenticator.AuthenticateAsync("token-1", TestContext.Current.CancellationToken)).ShouldBeNull();
    }

    [Fact]
    public async Task Last_activity_is_written_at_most_once_a_minute()
    {
        _clock.Advance(TimeSpan.FromSeconds(30));
        await _authenticator.AuthenticateAsync("token-1", TestContext.Current.CancellationToken);
        await _sessions.DidNotReceiveWithAnyArgs().RecordActivityAsync(default, default, Arg.Any<CancellationToken>());

        _clock.Advance(TimeSpan.FromSeconds(30));
        await _authenticator.AuthenticateAsync("token-1", TestContext.Current.CancellationToken);
        await _sessions.Received(1).RecordActivityAsync(_session.Id, _clock.GetUtcNow(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Tokens_longer_than_any_Flowe_issues_are_not_looked_up()
    {
        (await _authenticator.AuthenticateAsync(new string('x', 129), TestContext.Current.CancellationToken)).ShouldBeNull();

        await _sessions.DidNotReceiveWithAnyArgs().FindByTokenHashAsync(default!, Arg.Any<CancellationToken>());
    }
}
