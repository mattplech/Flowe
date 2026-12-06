// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Projects;

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A project permission (requirements §7.2), as results name it, so clients can show only the
/// controls the user's role allows. It mirrors Domain's catalog, which presentation code can't see (ADR 0001).
/// </summary>
public enum PermissionCode
{
    View,
    CreateTask,
    UpdateTask,
    DeleteTask,
    ManageTags,
    ManageColumns,
    ManageMembers,
    ViewActivityLog,
    PurgeTrash,
    ManageProject,
}

/// <summary>Converts Domain's permissions into the contract's, which have the same members.</summary>
public static class PermissionMapping
{
    public static PermissionCode ToContract(this ProjectPermission permission) => Enum.Parse<PermissionCode>(permission.ToString());
}
