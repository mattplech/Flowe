// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;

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

    /// <summary>The permission table of requirements §7.2, copied by hand: permission, then Owner, Admin, Member, Viewer.</summary>
    public static TheoryData<ProjectPermission, bool, bool, bool, bool> PermissionTable { get; } = new()
    {
        { ProjectPermission.View, true, true, true, true },
        { ProjectPermission.CreateTask, true, true, true, false },
        { ProjectPermission.UpdateTask, true, true, true, false },
        { ProjectPermission.DeleteTask, true, true, true, false },
        { ProjectPermission.ManageTags, true, true, true, false },
        { ProjectPermission.ManageColumns, true, true, false, false },
        { ProjectPermission.ManageMembers, true, true, false, false },
        { ProjectPermission.ViewActivityLog, true, true, false, false },
        { ProjectPermission.PurgeTrash, true, true, false, false },
        { ProjectPermission.ManageProject, true, false, false, false },
    };

    [Fact]
    public void Project_operations_need_a_signed_in_actor()
    {
        var policy = OperationPolicy.Project(ProjectPermission.View, OperationCategory.ProjectWork);

        Check(AuthorizationKind.Project, policy, actor: null).ShouldBe(Errors.Unauthenticated);
        Check(AuthorizationKind.Project, policy, RestApi).ShouldBeNull();
    }

    [Fact]
    public void Project_operations_are_refused_on_channels_their_category_excludes() =>
        Check(AuthorizationKind.Project, OperationPolicy.Project(ProjectPermission.ManageColumns, OperationCategory.DestructiveAdministrative), RestApi)
            .ShouldBe(Errors.ChannelNotAllowed);

    [Theory]
    [MemberData(nameof(PermissionTable))]
    public void Each_project_role_has_the_permissions_of_the_requirements(
        ProjectPermission permission,
        bool owner,
        bool admin,
        bool member,
        bool viewer)
    {
        var policy = OperationPolicy.Project(permission, OperationCategory.ProjectWork);
        (ProjectRole Role, bool Allowed)[] expectations =
            [(ProjectRole.Owner, owner), (ProjectRole.Admin, admin), (ProjectRole.Member, member), (ProjectRole.Viewer, viewer)];

        foreach (var (role, allowed) in expectations)
        {
            AuthorizationRules.CheckProject(policy, AccessAs(role)).ShouldBe(allowed ? null : Errors.Forbidden, role.Name);
        }
    }

    [Fact]
    public void A_project_without_access_is_not_found_rather_than_forbidden() =>
        AuthorizationRules.CheckProject(OperationPolicy.Project(ProjectPermission.ManageProject, OperationCategory.ProjectWork), access: null)
            .ShouldBe(Errors.ProjectNotFound);

    private static ProjectAccess AccessAs(ProjectRole role) => new(Guid.NewGuid(), "WEB", role.Permissions.ToHashSet());

    private static Error? Check(AuthorizationKind kind, OperationPolicy policy, Actor? actor, bool setupRequired = false) =>
        AuthorizationRules.Check(kind, policy, actor, setupRequired);
}
