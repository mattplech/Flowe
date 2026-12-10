// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Requests;

namespace Flowe.Application.Files.GetFile;

/// <summary>
/// A file's content, authorized by what the file belongs to (architecture: File storage): an
/// avatar, to any signed-in user. Attachments join with their feature.
/// </summary>
public sealed record GetFile(Guid Id) : IQuery<FileDownload>, IUserRequest;
