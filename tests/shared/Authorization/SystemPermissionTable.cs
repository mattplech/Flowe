// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Tests.Authorization;

/// <summary>
/// The table of requirements §6.7, copied by hand rather than derived from the code, so a wrong
/// entry in the code shows up as a difference (ADR 0024). Layer 1 of the authorization tests.
/// </summary>
internal static class SystemPermissionTable
{
    public static IReadOnlyList<(SystemPermission Permission, bool SuperAdmin, bool SystemAdmin)> Rows { get; } =
    [
        // Permission                              Super Admin  System Admin
        (SystemPermission.ManageUsers,             true,        true),
        (SystemPermission.ManageInvites,           true,        true),
        (SystemPermission.ManageSettings,          true,        true),
        (SystemPermission.ViewAuditLog,            true,        true),
        (SystemPermission.ManageAllProjects,       true,        true),
        (SystemPermission.ResetTwoFactor,          true,        false),
        (SystemPermission.ManageSystemAdmins,      true,        false),
        (SystemPermission.AccessProjectContent,    true,        false),
    ];

    /// <summary>The User role has no system permissions (requirements §6.7).</summary>
    public static bool Allows(SystemRole role, SystemPermission permission)
    {
        var row = Rows.Single(row => row.Permission == permission);
        return role switch
        {
            SystemRole.SuperAdmin => row.SuperAdmin,
            SystemRole.SystemAdmin => row.SystemAdmin,
            _ => false,
        };
    }
}
