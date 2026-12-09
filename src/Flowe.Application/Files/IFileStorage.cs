// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Files;

namespace Flowe.Application.Files;

/// <summary>
/// The content of files, on the files volume at <c>{kind}/{id}</c> (ADR 0019). Their records are
/// in the database; content is written before the record and deleted after it.
/// </summary>
public interface IFileStorage
{
    Task SaveAsync(FileKind kind, Guid id, ReadOnlyMemory<byte> content, CancellationToken cancellationToken);

    /// <summary>The file's content, or none if it isn't on the volume.</summary>
    Stream? OpenRead(FileKind kind, Guid id);

    /// <summary>Deletes the file's content; a file that isn't there is no error.</summary>
    void Delete(FileKind kind, Guid id);

    /// <summary>Every file of a kind on the volume, with when it was written, for the orphaned files job.</summary>
    IReadOnlyList<StoredContent> List(FileKind kind);
}

/// <summary>A file on the volume, which may or may not have a record.</summary>
public sealed record StoredContent(Guid Id, DateTimeOffset WrittenAt);
