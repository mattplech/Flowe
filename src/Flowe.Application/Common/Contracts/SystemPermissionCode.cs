// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A system permission (requirements §6.7), as results name it. It mirrors Domain's catalog, which
/// presentation code can't see (ADR 0001).
/// </summary>
public enum SystemPermissionCode
{
    ManageUsers,
    ManageInvites,
    ManageSettings,
    ViewAuditLog,
    ManageAllProjects,
    ResetTwoFactor,
    ManageSystemAdmins,
    AccessProjectContent,
}

/// <summary>Converts Domain's system permissions into the contract's, which have the same members.</summary>
public static class SystemPermissionMapping
{
    public static SystemPermissionCode ToContract(this SystemPermission permission) =>
        Enum.Parse<SystemPermissionCode>(permission.ToString());
}
