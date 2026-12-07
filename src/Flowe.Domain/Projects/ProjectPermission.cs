// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;

namespace Flowe.Domain.Projects;

/// <summary>The project permissions of requirements §7.2. Code checks permissions, never role names (ADR 0003).</summary>
[SuppressMessage(
    "Naming",
    "CA1711:Identifiers should not have incorrect suffix",
    Justification = "The suffix is reserved for .NET Framework's code access security, which Flowe doesn't use. The name comes from the architecture's permission catalogs.")]
public enum ProjectPermission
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
