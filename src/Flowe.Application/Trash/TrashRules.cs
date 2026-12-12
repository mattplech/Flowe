// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Domain.Projects;

namespace Flowe.Application.Trash;

/// <summary>Who may see, restore and permanently delete what in the trash (requirements §8.8).</summary>
internal static class TrashRules
{
    public static TrashVisibility VisibilityOf(ProjectAccess access) => new(
        Tasks: access.Has(ProjectPermission.DeleteTask),
        Columns: access.Has(ProjectPermission.ManageColumns),
        Tags: access.Has(ProjectPermission.ManageTags));

    /// <summary>
    /// A task in the trash on its own, in a column on the board, is seen with DeleteTask; every task
    /// in a column in the trash only with ManageColumns, deleted on its own or not.
    /// </summary>
    public static bool CanSeeTask(ProjectAccess access, bool columnInTrash) =>
        columnInTrash ? access.Has(ProjectPermission.ManageColumns) : access.Has(ProjectPermission.DeleteTask);
}
