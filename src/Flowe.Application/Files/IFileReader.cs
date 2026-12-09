// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Files;

namespace Flowe.Application.Files;

/// <summary>File records for downloads.</summary>
public interface IFileReader
{
    Task<FileRecord?> FindAsync(Guid id, CancellationToken cancellationToken);
}

/// <summary>What a download needs to know of a file: what it belongs to and how to serve it.</summary>
public sealed record FileRecord(Guid Id, FileKind Kind, string ContentType, long Size);
