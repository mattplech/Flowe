// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Frozen;

namespace Flowe.Domain.Users;

/// <summary>The fixed map from system roles to their permissions (requirements §6.7, ADR 0003).</summary>
public static class SystemRoles
{
    private static readonly FrozenSet<SystemPermission> SystemAdminPermissions = FrozenSet.Create(
        SystemPermission.ManageUsers,
        SystemPermission.ManageInvites,
        SystemPermission.ManageSettings,
        SystemPermission.ViewAuditLog,
        SystemPermission.ManageAllProjects);

    private static readonly FrozenSet<SystemPermission> SuperAdminPermissions = FrozenSet.Create(
        [
            .. SystemAdminPermissions,
            SystemPermission.ResetTwoFactor,
            SystemPermission.ManageSystemAdmins,
            SystemPermission.AccessProjectContent,
        ]);

    public static IReadOnlySet<SystemPermission> PermissionsOf(SystemRole role) => role switch
    {
        SystemRole.User => [],
        SystemRole.SystemAdmin => SystemAdminPermissions,
        SystemRole.SuperAdmin => SuperAdminPermissions,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Not a system role."),
    };

    /// <summary>Super Admin &gt; System Admin &gt; User. Empty ranks in the audit log count as the lowest (ADR 0027).</summary>
    public static int RankOf(SystemRole role) => (int)role;
}
