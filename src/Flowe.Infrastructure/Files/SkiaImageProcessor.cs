// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Results;
using Flowe.Application.Files;
using Flowe.Application.Profile;
using SkiaSharp;

namespace Flowe.Infrastructure.Files;

/// <summary>
/// Image checks and re-encoding with SkiaSharp (ADR 0045). The type comes from the content's first
/// bytes; only JPEG, PNG and WebP are accepted, whatever the file is called. Encoding from pixels
/// writes no metadata, so the original's EXIF data, GPS location included, never reaches the result.
/// </summary>
internal sealed class SkiaImageProcessor : IImageProcessor
{
    private const int WebpQuality = 85;

    private static readonly SKEncodedImageFormat[] Accepted =
        [SKEncodedImageFormat.Jpeg, SKEncodedImageFormat.Png, SKEncodedImageFormat.Webp];

    /// <summary>Mipmaps keep a large photo from aliasing when it shrinks to 64 pixels.</summary>
    private static readonly SKSamplingOptions Sampling = new(SKFilterMode.Linear, SKMipmapMode.Linear);

    public Result<ImageInfo> Identify(ReadOnlyMemory<byte> content)
    {
        using var data = SKData.CreateCopy(content.Span);
        using var codec = SKCodec.Create(data);
        if (codec is null || !Accepted.Contains(codec.EncodedFormat))
        {
            return ProfileErrors.UnsupportedImage;
        }

        // Only the header has been read: a small file that claims huge dimensions is refused here.
        if ((long)codec.Info.Width * codec.Info.Height > FileLimits.MaxImagePixels)
        {
            return ProfileErrors.TooManyPixels;
        }

        // The browser shows the image turned as its camera recorded it, and the square is chosen there.
        return IsSideways(codec.EncodedOrigin)
            ? new ImageInfo(codec.Info.Height, codec.Info.Width)
            : new ImageInfo(codec.Info.Width, codec.Info.Height);
    }

    public Result<AvatarImages> CropAvatar(ReadOnlyMemory<byte> content, AvatarCrop crop)
    {
        using var data = SKData.CreateCopy(content.Span);
        using var codec = SKCodec.Create(data);
        if (codec is null || !Accepted.Contains(codec.EncodedFormat)
            || (long)codec.Info.Width * codec.Info.Height > FileLimits.MaxImagePixels)
        {
            return ProfileErrors.UnsupportedImage;
        }

        var (width, height) = (codec.Info.Width, codec.Info.Height);
        var (orientedWidth, orientedHeight) = IsSideways(codec.EncodedOrigin) ? (height, width) : (width, height);
        if ((long)crop.X + crop.Size > orientedWidth || (long)crop.Y + crop.Size > orientedHeight)
        {
            return ProfileErrors.CropOutsideImage;
        }

        // Only the first frame: an animation's further frames are never decoded.
        using var decoded = new SKBitmap(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
        var result = codec.GetPixels(decoded.Info, decoded.GetPixels(), new SKCodecOptions(0));
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            return ProfileErrors.UnsupportedImage;
        }

        using var image = SKImage.FromBitmap(decoded);
        var orientation = OrientationOf(codec.EncodedOrigin, width, height);
        return new AvatarImages(
            Render(image, orientation, crop, AvatarImages.LargeSize),
            Render(image, orientation, crop, AvatarImages.SmallSize));
    }

    /// <summary>Draws the chosen square of the turned image into a square of the given size, as WebP.</summary>
    private static byte[] Render(SKImage image, SKMatrix orientation, AvatarCrop crop, int size)
    {
        using var target = new SKBitmap(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Premul));
        using (var canvas = new SKCanvas(target))
        {
            canvas.Clear(SKColors.Transparent);
            canvas.Scale(size / (float)crop.Size);
            canvas.Translate(-crop.X, -crop.Y);
            canvas.Concat(in orientation);
            canvas.DrawImage(image, 0, 0, Sampling);
        }

        using var encoded = target.Encode(SKEncodedImageFormat.Webp, WebpQuality);
        return encoded.ToArray();
    }

    /// <summary>EXIF orientations 5 to 8 turn the image by a quarter, which swaps its width and height.</summary>
    private static bool IsSideways(SKEncodedOrigin origin) =>
        origin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;

    /// <summary>
    /// Maps a pixel of the stored image to where the camera meant it to be, for each EXIF orientation;
    /// <paramref name="width"/> and <paramref name="height"/> are the stored image's.
    /// </summary>
    private static SKMatrix OrientationOf(SKEncodedOrigin origin, int width, int height) => origin switch
    {
        SKEncodedOrigin.TopRight => new SKMatrix(-1, 0, width, 0, 1, 0, 0, 0, 1),
        SKEncodedOrigin.BottomRight => new SKMatrix(-1, 0, width, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.BottomLeft => new SKMatrix(1, 0, 0, 0, -1, height, 0, 0, 1),
        SKEncodedOrigin.LeftTop => new SKMatrix(0, 1, 0, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightTop => new SKMatrix(0, -1, height, 1, 0, 0, 0, 0, 1),
        SKEncodedOrigin.RightBottom => new SKMatrix(0, -1, height, -1, 0, width, 0, 0, 1),
        SKEncodedOrigin.LeftBottom => new SKMatrix(0, 1, 0, -1, 0, width, 0, 0, 1),
        _ => SKMatrix.Identity,
    };
}
