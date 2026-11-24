// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace Flowe.Domain.Users;

/// <summary>The system permissions of requirements §6.7. Code checks permissions, never role names (ADR 0003).</summary>
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "The suffix is reserved for .NET Framework's code access security, which Flowe doesn't use. The name comes from the architecture's permission catalogs.")]
public enum SystemPermission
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
