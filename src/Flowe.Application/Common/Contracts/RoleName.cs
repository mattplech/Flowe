// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Projects;

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A built-in project role (requirements §7.2), as requests and results name it, highest rank
/// first. It mirrors Domain's roles, which presentation code can't see (ADR 0001).
/// </summary>
public enum RoleName
{
    Owner,
    Admin,
    Member,
    Viewer,
}

/// <summary>Converts between the contract's role names and Domain's built-in roles.</summary>
public static class RoleMapping
{
    public static ProjectRole ToDomain(this RoleName role) => role switch
    {
        RoleName.Owner => ProjectRole.Owner,
        RoleName.Admin => ProjectRole.Admin,
        RoleName.Member => ProjectRole.Member,
        RoleName.Viewer => ProjectRole.Viewer,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Not a project role."),
    };

    public static RoleName ToContract(this ProjectRole role) => Enum.Parse<RoleName>(role.Name);

    public static RoleName RoleNameOf(Guid roleId) => ProjectRole.ById(roleId).ToContract();
}
