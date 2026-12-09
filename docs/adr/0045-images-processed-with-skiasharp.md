# 0045. Images are processed with SkiaSharp

- **Status:** Accepted (2026-12-09)
- **Date:** 2026-12-09
- **Related:** requirements §6.1, §14.3 · architecture: [File storage](../architecture.md#18-file-storage), [Libraries](../architecture.md#24-libraries) · ADR 0019, ADR 0028

## Context

[ADR 0019](0019-file-storage.md) chose ImageSharp to check, crop and re-encode uploaded images, because it is pure .NET, and [ADR 0028](0028-licensing-and-dependency-policy.md) accepted its "Six Labors Split License", which grants Apache-2.0 terms to open-source projects.

When avatars were built, ImageSharp had changed in a way that ADR didn't foresee:

- **From 3.2.0 on, every Release build checks for a Six Labors license key** (`SixLaborsLicenseKey` or a `sixlabors.lic` file) and fails without one, although the license text still grants Apache-2.0 terms to open-source use. CI, the Docker image build and everyone who builds Flowe from source would need a key.
- **3.1.12, the last version without the check, has six published advisories,** all fixed only in 3.2.0 and later. Four concern TIFF or a filter Flowe never loads, but GHSA-gwg2-r3hj-4w44 (ICC profile parsing allocates from unvalidated sizes) is reachable from an uploaded JPEG, PNG or WebP image. NuGet's audit also fails the build on them.

No other pure .NET library decodes and encodes WebP, so every alternative brings a native library.

## Decision

Flowe processes images with **SkiaSharp**, the .NET binding of Google's Skia graphics library (MIT, maintained under the .NET Foundation), with `SkiaSharp.NativeAssets.Linux.NoDependencies`, whose Linux library is linked with its own dependencies and runs in the chiseled image without further packages.

What ADR 0019 requires of image processing stays as it was:

- The type comes from the content's first bytes (`SKCodec`); only JPEG, PNG and WebP are accepted.
- Dimensions are read from the header before anything is decoded; images over 50 megapixels are refused.
- Only the first frame is decoded.
- The image is turned as its EXIF orientation says, the chosen square cut out, and the result written as WebP at 256 and 64 pixels. Encoding from pixels writes no metadata, so the original's EXIF data, GPS location included, never reaches the stored file.
- Images are processed one at a time, through the work limiter.

## Alternatives considered

- **ImageSharp 3.2 or later with a license key.** Keeps a pure .NET library, but every build of Flowe, by its CI, its Docker build and anyone building from source, would depend on a key issued by Six Labors. An open-source project shouldn't need a vendor's key to build.
- **ImageSharp 3.1.12, decoding without metadata and with the advisories suppressed.** Skipping metadata avoids the ICC parsing, but phone photos then lose their EXIF orientation, and the version gets no further security fixes.
- **NetVips (libvips).** The fastest and most frugal with memory, but libvips reads many more formats (TIFF, SVG, PDF and more) unless restricted, and its native bundle is larger.
- **Magick.NET (ImageMagick).** Every feature, but by far the largest native bundle and attack surface, with a long history of vulnerabilities; it needs a policy to restrict its formats.

## Consequences

- Image decoding is native code. A memory bug in it is a bug in Skia, whose decoders Chrome uses and Google fuzzes continuously; Dependabot proposes SkiaSharp's updates like any other package's.
- The image carries Skia's native library for Linux (about 10 MB). Windows and macOS builds for development get theirs from SkiaSharp's own packages.
- Building Flowe needs no key or account anywhere.
