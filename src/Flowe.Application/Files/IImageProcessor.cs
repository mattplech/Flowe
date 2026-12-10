// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Results;

namespace Flowe.Application.Files;

/// <summary>
/// Checks and re-encodes uploaded images (ADR 0019). The type comes from the content, never from
/// the file name or the type the browser claims.
/// </summary>
public interface IImageProcessor
{
    /// <summary>
    /// Reads only the image's header: whether it is a JPEG, PNG or WebP image, and its size, which
    /// must be at most 50 megapixels. Cheap, so it runs before the work limiter.
    /// </summary>
    Result<ImageInfo> Identify(ReadOnlyMemory<byte> content);

    /// <summary>
    /// Decodes the first frame, cuts out the square the user chose and writes it as WebP at 256 and
    /// 64 pixels, without the original's metadata. Expensive: callers run it through the work limiter.
    /// </summary>
    Result<AvatarImages> CropAvatar(ReadOnlyMemory<byte> content, AvatarCrop crop);
}

/// <summary>An uploaded image's dimensions, in pixels.</summary>
public sealed record ImageInfo(int Width, int Height);

/// <summary>The square of the original image the avatar shows: its top-left corner and side, in the original's pixels.</summary>
public sealed record AvatarCrop(int X, int Y, int Size);

/// <summary>An avatar's two sizes, as WebP.</summary>
public sealed record AvatarImages(byte[] Large, byte[] Small)
{
    public const string ContentType = "image/webp";

    public const int LargeSize = 256;

    public const int SmallSize = 64;
}
