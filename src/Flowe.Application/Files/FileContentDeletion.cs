// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Events;
using Flowe.Domain.Files;

namespace Flowe.Application.Files;

/// <summary>
/// Deletes a file's content once the removal of its record has committed (ADR 0019). If this
/// fails, the content is an orphan, which the daily job removes.
/// </summary>
internal sealed class FileContentDeletion(IFileStorage storage) : IAfterCommitEventHandler<StoredFileDeleted>
{
    public Task HandleAsync(StoredFileDeleted domainEvent, CancellationToken cancellationToken)
    {
        storage.Delete(domainEvent.Kind, domainEvent.FileId);
        return Task.CompletedTask;
    }
}
