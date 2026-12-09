// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Common.Contracts;

/// <summary>
/// A user's avatar (requirements §6.1): the files of its two sizes, 256 and 64 pixels square, each
/// downloaded from <c>/api/v1/files/{id}</c>. A new avatar has new files, so their content never changes.
/// </summary>
public sealed record Avatar(Guid FileId, Guid ThumbnailFileId);
