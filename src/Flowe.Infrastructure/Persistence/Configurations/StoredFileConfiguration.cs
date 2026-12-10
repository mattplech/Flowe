// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Files;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

/// <summary>The records of the files on the files volume (ADR 0019).</summary>
internal sealed class StoredFileConfiguration : IEntityTypeConfiguration<StoredFile>
{
    public void Configure(EntityTypeBuilder<StoredFile> builder)
    {
        builder.ToTable("files");
        builder.HasKey(file => file.Id);
        builder.Property(file => file.Id).ValueGeneratedNever();
        builder.Property(file => file.Kind)
            .HasConversion<SnakeCaseEnumConverter<FileKind>>()
            .HasMaxLength(SnakeCaseEnumConverter<FileKind>.MaxLength);
        builder.Property(file => file.ContentType).HasMaxLength(StoredFile.ContentTypeMaxLength);
        builder.Property(file => file.Hash).HasMaxLength(StoredFile.HashLength).IsFixedLength();

        // Users are anonymized rather than deleted (requirements §6.9).
        builder.HasOne<User>().WithMany().HasForeignKey(file => file.UploadedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(file => file.UploadedBy);
    }
}
