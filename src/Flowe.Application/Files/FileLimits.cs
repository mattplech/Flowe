// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Application.Files;

/// <summary>The configured size limits of uploads (architecture: File storage), 5 MB for avatars by default.</summary>
public sealed record FileLimits(long MaxAvatarBytes)
{
    /// <summary>Images with more pixels are refused before they are decoded (ADR 0019).</summary>
    public const long MaxImagePixels = 50_000_000;
}
