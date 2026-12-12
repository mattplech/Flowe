// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// The named query filter that hides deleted project items everywhere (requirements §5.4,
/// architecture: Soft delete, trash and archive): tasks, columns and tags in the trash, and the
/// tasks of columns in the trash. Trash and restore queries switch it off by name; so do lookups
/// that must see deleted rows, such as the ordering keys they keep reserved.
/// </summary>
internal static class SoftDelete
{
    public const string Filter = "SoftDelete";
}
