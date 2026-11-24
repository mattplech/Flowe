// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Application.Common.Actors;
using Flowe.Application.Logs;
using Flowe.Application.Tests.Fakes;
using Flowe.Application.Users;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;

namespace Flowe.Application.Tests.Logs;

/// <summary>ADR 0027: the recorder is the only code that fills the ranks, from the users as they are at that moment.</summary>
public sealed class AuditRecorderTests
{
    private readonly ActorContext _actorContext = new();
    private readonly IRequestContext _requestContext = Substitute.For<IRequestContext>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IAuditLog _auditLog = Substitute.For<IAuditLog>();
    private readonly AuditRecorder _recorder;
    private AuditLogEntry? _entry;

    public AuditRecorderTests()
    {
        _requestContext.IpAddress.Returns(IPAddress.Parse("192.0.2.10"));
        _requestContext.UserAgent.Returns("Mozilla/5.0");
        _auditLog.When(log => log.Add(Arg.Any<AuditLogEntry>())).Do(call => _entry = call.Arg<AuditLogEntry>());
        _recorder = new AuditRecorder(_actorContext, _requestContext, _users, _auditLog, new FakeTimeProvider(TestData.Now));
    }

    [Fact]
    public async Task A_request_without_an_actor_is_identified_by_its_IP_address()
    {
        var jana = TestData.SuperAdmin();
        _users.FindAsync(jana.Id, Arg.Any<CancellationToken>()).Returns(jana);

        await _recorder.RecordAsync(AuditActions.SignedIn, jana.Id, TestContext.Current.CancellationToken);

        _entry.ShouldNotBeNull();
        _entry.OccurredAt.ShouldBe(TestData.Now);
        _entry.ActorUserId.ShouldBeNull();
        _entry.ActorRank.ShouldBeNull();
        _entry.ActorChannel.ShouldBe(AccessChannel.Browser);
        _entry.IpAddress.ShouldBe(IPAddress.Parse("192.0.2.10"));
        _entry.UserAgent.ShouldBe("Mozilla/5.0");
        _entry.Action.ShouldBe(AuditActions.SignedIn);
        _entry.TargetUserId.ShouldBe(jana.Id);
        _entry.TargetUsername.ShouldBe("jana");
        _entry.TargetRank.ShouldBe(3);
    }

    [Fact]
    public async Task An_actor_is_recorded_with_its_rank_at_that_moment()
    {
        var jana = TestData.SuperAdmin();
        _users.FindAsync(jana.Id, Arg.Any<CancellationToken>()).Returns(jana);
        _actorContext.Set(TestData.BrowserActor(jana));

        await _recorder.RecordAsync(AuditActions.SignedIn, targetUserId: null, TestContext.Current.CancellationToken);

        _entry!.ActorUserId.ShouldBe(jana.Id);
        _entry.ActorRank.ShouldBe(3);
        _entry.TargetRank.ShouldBeNull();
    }

    [Fact]
    public async Task A_name_that_matches_no_account_is_recorded_as_entered() =>
        await RecordUnknown("nobody", expectedUsername: "nobody");

    [Fact]
    public async Task Long_user_agents_are_cut()
    {
        _requestContext.UserAgent.Returns(new string('x', 2000));

        await _recorder.RecordAsync(AuditActions.SignInFailed, targetUserId: null, TestContext.Current.CancellationToken);

        _entry!.UserAgent!.Length.ShouldBe(AuditLogEntry.UserAgentMaxLength);
    }

    private async Task RecordUnknown(string entered, string expectedUsername)
    {
        await _recorder.RecordAsync(AuditActions.SignInFailed, targetUserId: null, TestContext.Current.CancellationToken, entered);

        _entry!.TargetUserId.ShouldBeNull();
        _entry.TargetUsername.ShouldBe(expectedUsername);
        _entry.TargetRank.ShouldBeNull();
    }
}
