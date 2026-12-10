// SPDX-License-Identifier: AGPL-3.0-or-later

using SkiaSharp;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>Images made for the tests: plain ones in each format, and crafted ones (ADR 0019).</summary>
internal static class TestImages
{
    /// <summary>A picture whose left half is red and right half blue, so a test can see which part an avatar shows.</summary>
    public static byte[] Halves(int width, int height, SKEncodedImageFormat format = SKEncodedImageFormat.Png)
    {
        using var bitmap = new SKBitmap(width, height);
        using (var canvas = new SKCanvas(bitmap))
        {
            using var red = new SKPaint { Color = SKColors.Red };
            using var blue = new SKPaint { Color = SKColors.Blue };
            canvas.DrawRect(0, 0, width / 2f, height, red);
            canvas.DrawRect(width / 2f, 0, width - (width / 2f), height, blue);
        }

        using var data = bitmap.Encode(format, 90);
        return data.ToArray();
    }

    /// <summary>
    /// A PNG header that claims the given size with no image data behind it: a decompression bomb
    /// is refused from its header, before anything is decoded.
    /// </summary>
    public static byte[] PngHeaderClaiming(int width, int height)
    {
        var png = Halves(4, 4);
        var claimed = png.ToArray();

        // The IHDR chunk follows the 8-byte signature and its own length and type: width at 16, height at 20.
        WriteBigEndian(claimed, 16, width);
        WriteBigEndian(claimed, 20, height);
        WriteBigEndian(claimed, 29, (int)Crc32(claimed.AsSpan(12, 17)));
        return claimed;
    }

    /// <summary>The colour at the centre of an encoded image.</summary>
    public static SKColor CentreOf(byte[] encoded)
    {
        using var bitmap = SKBitmap.Decode(encoded);
        return bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2);
    }

    public static (int Width, int Height) SizeOf(byte[] encoded)
    {
        using var codec = SKCodec.Create(new MemoryStream(encoded));
        return (codec.Info.Width, codec.Info.Height);
    }

    private static void WriteBigEndian(byte[] buffer, int offset, int value)
    {
        buffer[offset] = (byte)(value >> 24);
        buffer[offset + 1] = (byte)(value >> 16);
        buffer[offset + 2] = (byte)(value >> 8);
        buffer[offset + 3] = (byte)value;
    }

    private static uint Crc32(ReadOnlySpan<byte> bytes)
    {
        var crc = 0xFFFFFFFFu;
        foreach (var b in bytes)
        {
            crc ^= b;
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : crc >> 1;
            }
        }

        return ~crc;
    }
}
