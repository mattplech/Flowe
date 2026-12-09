// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;

namespace Flowe.Domain.Files;

/// <summary>
/// The record of a file on the files volume (ADR 0019): its kind, the type detected from its
/// content, its size and SHA-256 hash, who uploaded it and when. A file's content never changes;
/// a new upload is a new file with a new ID.
/// </summary>
public sealed class StoredFile : AggregateRoot
{
    /// <summary>The longest content type stored, such as <c>image/webp</c>.</summary>
    public const int ContentTypeMaxLength = 100;

    /// <summary>A SHA-256 hash, in lowercase hexadecimal.</summary>
    public const int HashLength = 64;

    /// <summary>For EF Core, which sets the properties itself.</summary>
    private StoredFile()
    {
    }

    public Guid Id { get; private set; }

    public FileKind Kind { get; private set; }

    public string ContentType { get; private set; } = null!;

    public long Size { get; private set; }

    public string Hash { get; private set; } = null!;

    public Guid UploadedBy { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static StoredFile Create(
        Guid id,
        FileKind kind,
        string contentType,
        long size,
        string hash,
        Guid uploadedBy,
        DateTimeOffset now) =>
        new()
        {
            Id = id,
            Kind = kind,
            ContentType = contentType,
            Size = size,
            Hash = hash,
            UploadedBy = uploadedBy,
            CreatedAt = now,
        };

    /// <summary>
    /// Called before the record is removed, so the file's content is deleted from the volume once
    /// the removal has committed (ADR 0019).
    /// </summary>
    public void Delete() => Raise(new StoredFileDeleted(Id, Kind));
}

/// <summary>What a file belongs to, which decides who may download it (architecture: File storage).</summary>
public enum FileKind
{
    /// <summary>A user's avatar, which any signed-in user may see.</summary>
    Avatar,
}

/// <summary>A file's record was removed; its content goes from the volume after the commit.</summary>
public sealed record StoredFileDeleted(Guid FileId, FileKind Kind) : IDomainEvent;
