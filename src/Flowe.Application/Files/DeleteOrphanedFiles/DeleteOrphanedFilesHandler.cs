// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Domain.Files;

namespace Flowe.Application.Files.DeleteOrphanedFiles;

internal sealed class DeleteOrphanedFilesHandler(
    IStoredFileRepository files,
    IFileStorage storage,
    TimeProvider timeProvider) : ICommandHandler<DeleteOrphanedFiles, OrphanedFileCleanup>, IHasPolicy
{
    private static readonly TimeSpan MinimumAge = TimeSpan.FromHours(24);

    public static OperationPolicy Policy { get; } = OperationPolicy.Internal();

    public async Task<Result<OrphanedFileCleanup>> HandleAsync(DeleteOrphanedFiles command, CancellationToken cancellationToken)
    {
        var cutoff = timeProvider.GetUtcNow() - MinimumAge;
        var deleted = 0;
        foreach (var kind in Enum.GetValues<FileKind>())
        {
            var old = storage.List(kind).Where(file => file.WrittenAt < cutoff).Select(file => file.Id).ToList();
            var recorded = await files.FindRecordedAsync(old, cancellationToken);
            foreach (var orphan in old.Where(id => !recorded.Contains(id)))
            {
                storage.Delete(kind, orphan);
                deleted++;
            }
        }

        return new OrphanedFileCleanup(deleted);
    }
}
