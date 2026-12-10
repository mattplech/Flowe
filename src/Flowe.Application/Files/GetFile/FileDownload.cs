// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Files.GetFile;

/// <summary>
/// A file to send: its content, which the receiver disposes of, its detected type and length,
/// and whether it may be cached for good, because its content never changes and nobody's access
/// to it ends (avatars).
/// </summary>
public sealed record FileDownload(Stream Content, string ContentType, long Length, bool Immutable);
