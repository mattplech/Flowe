// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Persistence;

namespace Flowe.Application.Trash;

/// <summary>How many items a permanent deletion from the trash removed.</summary>
/// <param name="Columns">Columns, each with every task in it.</param>
/// <param name="Tasks">Tasks in the trash on their own; those that went only with their column aren't counted.</param>
/// <param name="Tags">Tags.</param>
public sealed record TrashPurge(int Columns, int Tasks, int Tags)
{
    public override string ToString() => $"{Columns} columns, {Tasks} tasks and {Tags} tags deleted permanently";
}

internal static class TrashPurges
{
    /// <summary>Records one activity entry for each item, as if it had been deleted on its own (architecture: Hot paths and bulk changes).</summary>
    public static void Record(IUnitOfWork unitOfWork, PurgedTrash purged)
    {
        foreach (var column in purged.Columns)
        {
            unitOfWork.Record(column);
        }

        foreach (var task in purged.Tasks)
        {
            unitOfWork.Record(task);
        }

        foreach (var tag in purged.Tags)
        {
            unitOfWork.Record(tag);
        }
    }

    public static TrashPurge Count(PurgedTrash purged) => new(purged.Columns.Count, purged.Tasks.Count, purged.Tags.Count);
}
