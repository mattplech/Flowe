// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Files.DeleteOrphanedFiles;

/// <summary>
/// The daily orphaned files job (architecture: Background jobs): deletes files on the volume that
/// no record refers to and that are older than 24 hours, such as those a crash left between
/// writing a file and recording it. Younger files may still be on their way to being recorded.
/// Safe to run twice.
/// </summary>
public sealed record DeleteOrphanedFiles : ICommand<OrphanedFileCleanup>, IInternalRequest;

/// <summary>How many orphaned files the job deleted, for the application log.</summary>
public sealed record OrphanedFileCleanup(int DeletedFiles)
{
    public override string ToString() => $"{DeletedFiles} orphaned files deleted";
}
