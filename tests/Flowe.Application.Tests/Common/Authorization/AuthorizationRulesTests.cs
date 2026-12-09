// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Results;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;
using Flowe.Tests.Authorization;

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
    public static TheoryData<ProjectPermission, bool, bool, bool, bool> PermissionTable { get; } =
    [
        .. AuthorizationRuleTables.ProjectPermissions.Select(row =>
            new TheoryDataRow<ProjectPermission, bool, bool, bool, bool>(row.Permission, row.Owner, row.Admin, row.Member, row.Viewer)),
    ];

    /// <summary>The table of requirements §6.7: permission, then Super Admin, System Admin.</summary>
    public static TheoryData<SystemPermission, bool, bool> SystemPermissionRows { get; } =
        [.. SystemPermissionTable.Rows.Select(row => new TheoryDataRow<SystemPermission, bool, bool>(row.Permission, row.SuperAdmin, row.SystemAdmin))];

    [Theory]
    [MemberData(nameof(SystemPermissionRows))]
    public void Each_system_role_may_use_the_system_permissions_of_the_requirements(SystemPermission permission, bool superAdmin, bool systemAdmin)
    {
        var policy = OperationPolicy.System(permission, OperationCategory.ReadOnlyAdministration);
        (SystemRole Role, bool Allowed)[] expectations =
            [(SystemRole.SuperAdmin, superAdmin), (SystemRole.SystemAdmin, systemAdmin), (SystemRole.User, false)];

        foreach (var (role, allowed) in expectations)
        {
            AuthorizationRules.CheckSystem(policy, SystemRoles.PermissionsOf(role))
                .ShouldBe(allowed ? null : Errors.SystemPermissionMissing, role.ToString());
        }
    }

    [Fact]
    public void System_operations_need_a_signed_in_actor() =>
        Check(AuthorizationKind.System, OperationPolicy.System(SystemPermission.ManageInvites, OperationCategory.ReadOnlyAdministration), actor: null)
            .ShouldBe(Errors.Unauthenticated);

    [Fact]
    public void Browser_only_system_operations_are_refused_on_other_channels() =>
        Check(AuthorizationKind.System, OperationPolicy.System(SystemPermission.ManageInvites, OperationCategory.DestructiveAdministrative), RestApi)
            .ShouldBe(Errors.ChannelNotAllowed);

    [Theory]
    [InlineData(0, true)]
    [InlineData(14, true)]
    [InlineData(15, false)]
    [InlineData(60, false)]
    public void Re_authentication_counts_for_15_minutes(int minutesAgo, bool allowed)
    {
        var policy = OperationPolicy.System(SystemPermission.ManageInvites, OperationCategory.DestructiveAdministrative).WithReauthentication();
        var now = new DateTimeOffset(2026, 12, 9, 10, 0, 0, TimeSpan.Zero);
        var actor = Browser with { ReauthenticatedAt = now - TimeSpan.FromMinutes(minutesAgo) };

        AuthorizationRules.CheckReauthentication(policy, actor, now).ShouldBe(allowed ? null : Errors.ReauthenticationRequired);
    }

    [Fact]
    public void Operations_without_re_authentication_never_ask_for_it() =>
        AuthorizationRules.CheckReauthentication(
                OperationPolicy.User(OperationCategory.SignInAndCredentials),
                Browser with { ReauthenticatedAt = DateTimeOffset.MinValue },
                DateTimeOffset.MaxValue)
            .ShouldBeNull();

    [Fact]
    public void Only_browser_only_operations_can_ask_for_re_authentication() =>
        Should.Throw<InvalidOperationException>(() => OperationPolicy.User(OperationCategory.ProjectWork).WithReauthentication());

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
