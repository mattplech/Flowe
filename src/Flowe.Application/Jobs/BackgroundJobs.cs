// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts.CleanUpExpiredCredentials;
using Flowe.Application.Files.DeleteOrphanedFiles;
using Flowe.Application.Trash;
using Flowe.Application.Trash.PurgeExpiredTrash;

namespace Flowe.Application.Jobs;

/// <summary>The jobs the scheduler runs (architecture: Background jobs). The others join with their features.</summary>
public static class BackgroundJobs
{
    public static IReadOnlyList<JobDefinition> All { get; } =
    [
        JobDefinition.For<CleanUpExpiredCredentials, CredentialCleanup>(
            "Credential cleanup",
            TimeSpan.FromHours(1),
            new CleanUpExpiredCredentials()),
        JobDefinition.For<PurgeExpiredTrash, TrashPurge>(
            "Trash purge",
            TimeSpan.FromHours(1),
            new PurgeExpiredTrash()),
        JobDefinition.For<DeleteOrphanedFiles, OrphanedFileCleanup>(
            "Orphaned files",
            TimeSpan.FromDays(1),
            new DeleteOrphanedFiles()),
    ];
}
