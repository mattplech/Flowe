// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;
using Flowe.Domain.Tasks;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

internal sealed class TagConfiguration : IEntityTypeConfiguration<Tag>
{
    /// <summary>The tag's name in lower case, which makes names unique regardless of letter case (requirements §8.6).</summary>
    public const string NameKey = "NameKey";

    public void Configure(EntityTypeBuilder<Tag> builder)
    {
        builder.ToTable("tags");
        builder.HasKey(tag => tag.Id);
        builder.Property(tag => tag.Id).ValueGeneratedNever();
        builder.Property(tag => tag.Name)
            .HasConversion(name => name.Value, value => TagName.Create(value))
            .HasMaxLength(TagName.MaxLength);
        builder.Property<string>(NameKey)
            .HasMaxLength(TagName.MaxLength)
            .HasComputedColumnSql("lower(name)", stored: true);
        builder.Property(tag => tag.Color)
            .HasConversion<SnakeCaseEnumConverter<PaletteColor>>()
            .HasMaxLength(SnakeCaseEnumConverter<PaletteColor>.MaxLength);

        builder.HasOne<Project>().WithMany().HasForeignKey(tag => tag.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(tag => tag.DeletedBy).OnDelete(DeleteBehavior.Restrict);

        // The hourly purge finds what went to the trash long enough ago (architecture: Background jobs).
        builder.HasIndex(tag => tag.DeletedAt).HasFilter("deleted_at IS NOT NULL");

        // Over every row, trash included: a name in the trash is still taken (architecture: Soft delete, trash and archive).
        builder.HasIndex(nameof(Tag.ProjectId), NameKey).IsUnique();

        builder.HasQueryFilter(SoftDelete.Filter, tag => tag.DeletedAt == null);
    }
}

internal sealed class TaskTagConfiguration : IEntityTypeConfiguration<TaskTag>
{
    public void Configure(EntityTypeBuilder<TaskTag> builder)
    {
        builder.ToTable("task_tags");
        builder.HasKey(row => new { row.TaskId, row.TagId });

        // Deleting a tag for good removes it from every task; a tag in the trash keeps its rows.
        builder.HasOne<Tag>().WithMany().HasForeignKey(row => row.TagId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(row => row.TagId);
    }
}
