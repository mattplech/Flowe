// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Domain.Tests.Users;

/// <summary>
/// The table of requirements §6.7, copied by hand rather than derived from the code, so a wrong
/// entry in the code shows up as a difference (ADR 0024).
/// </summary>
public sealed class SystemRolesTests
{
    public static TheoryData<SystemPermission, bool, bool> RequirementsTable { get; } = new()
    {
        // Permission                              Super Admin  System Admin
        { SystemPermission.ManageUsers,           true,        true },
        { SystemPermission.ManageInvites,         true,        true },
        { SystemPermission.ManageSettings,        true,        true },
        { SystemPermission.ViewAuditLog,          true,        true },
        { SystemPermission.ManageAllProjects,     true,        true },
        { SystemPermission.ResetTwoFactor,        true,        false },
        { SystemPermission.ManageSystemAdmins,    true,        false },
        { SystemPermission.AccessProjectContent,  true,        false },
    };

    [Theory]
    [MemberData(nameof(RequirementsTable))]
    public void Roles_hold_the_permissions_the_requirements_give_them(
        SystemPermission permission,
        bool superAdmin,
        bool systemAdmin)
    {
        SystemRoles.PermissionsOf(SystemRole.SuperAdmin).Contains(permission).ShouldBe(superAdmin);
        SystemRoles.PermissionsOf(SystemRole.SystemAdmin).Contains(permission).ShouldBe(systemAdmin);
    }

    [Fact]
    public void The_User_role_has_no_system_permissions() =>
        SystemRoles.PermissionsOf(SystemRole.User).ShouldBeEmpty();

    [Fact]
    public void Super_Admin_outranks_System_Admin_which_outranks_User()
    {
        SystemRoles.RankOf(SystemRole.SuperAdmin).ShouldBeGreaterThan(SystemRoles.RankOf(SystemRole.SystemAdmin));
        SystemRoles.RankOf(SystemRole.SystemAdmin).ShouldBeGreaterThan(SystemRoles.RankOf(SystemRole.User));
    }

    [Fact]
    public void Every_rank_is_above_the_empty_rank_of_the_audit_log() =>
        Enum.GetValues<SystemRole>().ShouldAllBe(role => SystemRoles.RankOf(role) > 0);
}
