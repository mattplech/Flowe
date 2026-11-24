// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Results;

namespace Flowe.Application.Tests.Common.Authorization;

/// <summary>The decision function of the architecture's Deny by default section, in the order its checks run.</summary>
public sealed class AuthorizationRulesTests
{
    private static readonly Actor Browser = Actor.BrowserSession(Guid.NewGuid(), Guid.NewGuid(), DateTimeOffset.MinValue, "UTC");
    private static readonly Actor RestApi = Browser with { Channel = AccessChannel.RestApi, ClientName = "Backup script" };

    [Fact]
    public void Internal_operations_run_only_as_the_System_actor()
    {
        Check(AuthorizationKind.Internal, OperationPolicy.Internal(), Actor.BackgroundJobs).ShouldBeNull();
        Check(AuthorizationKind.Internal, OperationPolicy.Internal(), Browser).ShouldBe(Errors.ChannelNotAllowed);
        Check(AuthorizationKind.Internal, OperationPolicy.Internal(), actor: null).ShouldBe(Errors.ChannelNotAllowed);
    }

    [Fact]
    public void The_System_actor_runs_nothing_else()
    {
        Check(AuthorizationKind.User, OperationPolicy.User(OperationCategory.ProjectWork), Actor.BackgroundJobs)
            .ShouldBe(Errors.ChannelNotAllowed);
        Check(AuthorizationKind.Anonymous, OperationPolicy.Anonymous(), Actor.BackgroundJobs)
            .ShouldBe(Errors.ChannelNotAllowed);
    }

    [Fact]
    public void Background_jobs_keep_running_while_setup_is_required() =>
        Check(AuthorizationKind.Internal, OperationPolicy.Internal(), Actor.BackgroundJobs, setupRequired: true).ShouldBeNull();

    [Fact]
    public void While_setup_is_required_only_setup_operations_run()
    {
        Check(AuthorizationKind.Anonymous, OperationPolicy.Anonymous(), actor: null, setupRequired: true)
            .ShouldBe(Errors.SetupRequired);
        Check(AuthorizationKind.Anonymous, OperationPolicy.Anonymous().DuringSetup(), actor: null, setupRequired: true)
            .ShouldBeNull();
    }

    [Fact]
    public void Setup_is_reported_before_a_missing_sign_in() =>
        Check(AuthorizationKind.User, OperationPolicy.User(OperationCategory.PersonalSettings), actor: null, setupRequired: true)
            .ShouldBe(Errors.SetupRequired);

    [Fact]
    public void User_operations_need_a_signed_in_actor()
    {
        var policy = OperationPolicy.User(OperationCategory.PersonalSettings);

        Check(AuthorizationKind.User, policy, actor: null).ShouldBe(Errors.Unauthenticated);
        Check(AuthorizationKind.User, policy, Browser).ShouldBeNull();
    }

    [Fact]
    public void User_operations_are_refused_on_channels_their_category_excludes()
    {
        Check(AuthorizationKind.User, OperationPolicy.User(OperationCategory.SignInAndCredentials), RestApi)
            .ShouldBe(Errors.ChannelNotAllowed);
        Check(AuthorizationKind.User, OperationPolicy.User(OperationCategory.PersonalSettings), RestApi)
            .ShouldBeNull();
    }

    [Fact]
    public void Anonymous_operations_need_no_actor()
    {
        Check(AuthorizationKind.Anonymous, OperationPolicy.Anonymous(), actor: null).ShouldBeNull();
        Check(AuthorizationKind.Anonymous, OperationPolicy.Anonymous(), Browser).ShouldBeNull();
    }

    private static Error? Check(AuthorizationKind kind, OperationPolicy policy, Actor? actor, bool setupRequired = false) =>
        AuthorizationRules.Check(kind, policy, actor, setupRequired);
}
