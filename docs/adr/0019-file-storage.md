# 0019. File storage

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Revised:** 2026-12-09 (step 4: images are processed with SkiaSharp instead of ImageSharp, whose later versions need a license key to build; [ADR 0045](0045-images-processed-with-skiasharp.md) records that decision, and the checks on uploads stay as they are)
- **Revised:** 2026-12-09 (correction: an avatar's address is that of its file, which a new avatar never reuses, so it needs no content hash to be cached for good)
- **Revised:** 2026-12-11 (correction: the instructions for operators moved from the README to [docs/self-hosting.md](../self-hosting.md); the list of volumes to back up is there)
- **Related:** requirements §4.2, §5.4, §6.1, §8.8, §8.10, §14.3 · architecture: [File storage](../architecture.md#18-file-storage), [Resource estimates](../architecture.md#29-resource-estimates)

## Context

A file storage abstraction backed by a Docker volume must exist from the start (§5.4): avatars first, attachments later. Requirements:

- uploads are validated by content, limited in size, and re-encoded when they are images;
- downloads are served with safe headers, and anything that isn't an image is downloaded rather than displayed (§14.3);
- avatars are JPEG, PNG or WebP, and can be cropped (§6.1);
- attachments follow their task into and out of the trash (§8.10).
- attachments count towards a per-user storage quota, 2 GB by default (§8.10).

Decoding images is the most memory-hungry thing Flowe does. A 50-megapixel photo needs about 200 MB of memory while it is being processed. A small, carefully crafted file can also claim enormous dimensions (a "decompression bomb"), and an animated image can hold hundreds of frames, each decoded into memory.

## Decision

- **Interface:** `IFileStorage` in Application (save, open, delete), implemented on the `/data/files` volume. A table records each file's kind, detected type, size, hash, uploading user and creation time.
- **Checking uploads:**
  - The type comes from the file's first bytes, never from its name or the type the browser claims.
  - Image dimensions are read *before* decoding. Images over 50 megapixels are refused.
  - Only the first frame is decoded (`MaxFrames = 1`); Flowe stores still images only.
  - Images are processed one at a time (configurable, through the work limiter of ADR 0018), which caps the extra memory at roughly 250 MB.
  - Images are re-encoded with ImageSharp, which also removes hidden metadata such as GPS location.
  - Avatars are cropped on the server from the original and the chosen rectangle, and stored as WebP at 256 and 64 pixels.
  - Attachments that aren't images are stored unchanged, with their detected type.
- **Downloads:** `/api/v1/files/{id}`, authorized by what the file belongs to.
  - Avatars: any signed-in user.
  - Attachments: View permission on the project, and, if the task is in the trash, the permission to see it there (§8.8).
- **Download headers:**
  - `X-Content-Type-Options: nosniff`;
  - `Content-Security-Policy: sandbox`;
  - `Content-Disposition: attachment` for anything that isn't an image;
  - file names cleaned of control and path characters, and encoded according to RFC 6266.
- **Caching:** an avatar's address is its file's, and a new avatar is a new file, so the content behind an address never changes. Avatars are served with `Cache-Control: private, max-age=31536000, immutable`. Attachments are `no-store`, like the rest of the API.
- **Consistency:**
  - The image is processed and the file written before the database transaction starts, so processing never holds a connection or a lock. The handler then locks the uploader's row, checks the quota again and records the file. If that fails, the file is deleted; a crash leaves an orphan, which a daily job removes.
  - When something is deleted, its file is removed after the commit.
- **Limits:** configurable, by default 5 MB for avatars and 25 MB for attachments.
- **Storage quota:** an attachment upload checks the sum of the uploader's attachment files, including those of trashed tasks, under a lock on the user's row, and refuses with `file.quota_exceeded`. Avatars don't count. The default of 2 GB (`FLOWE_STORAGE_QUOTA_PER_USER_MB`, 0 for no limit) is about 80 files at the size limit, or thousands of ordinary documents and screenshots.

## Alternatives considered

- **Files inside PostgreSQL.** Simplest backups, but it bloats the database and its dumps, and makes streaming large files harder.
- **S3-compatible object storage.** Unnecessary for a single server; the interface allows adding it later.
- **SkiaSharp or Magick.NET.** Both need native libraries, which complicate the container image. ImageSharp is pure .NET. Its "Six Labors Split License" grants Apache-2.0 terms to open-source projects such as Flowe (ADR 0028).
- **Processing many images in parallel.** Faster uploads under load, but memory use would be unbounded on small servers.
- **A quota per project instead of per user.** Matches how teams think about space, but one user could still fill the disk by creating projects; the project limit (§7.1) bounds that only loosely.

## Consequences

- The files volume is part of every backup ([docs/self-hosting.md](../self-hosting.md)).
- Tests use crafted files: wrong extensions, files that are valid in two formats, huge dimensions, hostile file names.
- Under heavy upload load, images queue up briefly instead of exhausting memory.
- A user who reaches the quota must delete attachments, or have the operator raise it. Settings shows the usage.
