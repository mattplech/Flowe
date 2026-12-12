// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;
using Flowe.Domain.Common;
using Flowe.Domain.Ordering;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

internal sealed class ColumnConfiguration : IEntityTypeConfiguration<Column>
{
    /// <summary>The column's name in lower case, which makes names unique regardless of letter case (requirements §8.2).</summary>
    public const string NameKey = "NameKey";

    public void Configure(EntityTypeBuilder<Column> builder)
    {
        builder.ToTable("columns");
        builder.HasKey(column => column.Id);
        builder.Property(column => column.Id).ValueGeneratedNever();
        builder.Property(column => column.Name)
            .HasConversion(name => name.Value, value => ColumnName.Create(value))
            .HasMaxLength(ColumnName.MaxLength);
        builder.Property<string>(NameKey)
            .HasMaxLength(ColumnName.MaxLength)
            .HasComputedColumnSql("lower(name)", stored: true);
        builder.Property(column => column.Color)
            .HasConversion<SnakeCaseEnumConverter<PaletteColor>>()
            .HasMaxLength(SnakeCaseEnumConverter<PaletteColor>.MaxLength);

        // Byte-wise, like the code compares keys (architecture: Ordering algorithm).
        builder.Property(column => column.OrderKey)
            .HasConversion(key => key.Value, value => OrderKey.Parse(value))
            .HasMaxLength(OrderKey.StorageMaxLength)
            .UseCollation("C");

        builder.HasOne<Project>().WithMany().HasForeignKey(column => column.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(column => column.DeletedBy).OnDelete(DeleteBehavior.Restrict);

        // The hourly purge finds what went to the trash long enough ago (architecture: Background jobs).
        builder.HasIndex(column => column.DeletedAt).HasFilter("deleted_at IS NOT NULL");
        builder.HasIndex(column => new { column.ProjectId, column.OrderKey }).IsUnique();
        builder.HasIndex(nameof(Column.ProjectId), NameKey).IsUnique();

        // One done column per project (architecture: Domain model).
        builder.HasIndex(column => column.ProjectId)
            .IsUnique()
            .HasDatabaseName("ix_columns_one_done_column")
            .HasFilter("is_done");

        builder.HasQueryFilter(SoftDelete.Filter, column => column.DeletedAt == null);
    }
}
