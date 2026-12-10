// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Files;

namespace Flowe.Application.Files;

/// <summary>File records for commands.</summary>
public interface IStoredFileRepository
{
    void Add(StoredFile file);

    Task<IReadOnlyList<StoredFile>> FindAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>Removes the records; their content is deleted after the commit, through <see cref="StoredFile.Delete"/>.</summary>
    void Remove(StoredFile file);

    /// <summary>Which of the IDs have a record, for the orphaned files job.</summary>
    Task<IReadOnlySet<Guid>> FindRecordedAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}
