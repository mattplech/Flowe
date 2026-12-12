// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;
using Flowe.Domain.Common;
using Flowe.Domain.Ordering;
using Flowe.Domain.Projects;
using Flowe.Domain.Tasks;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

internal sealed class TaskConfiguration : IEntityTypeConfiguration<TaskItem>
{
    public void Configure(EntityTypeBuilder<TaskItem> builder)
    {
        builder.ToTable("tasks");
        builder.HasKey(task => task.Id);
        builder.Property(task => task.Id).ValueGeneratedNever();
        builder.Property(task => task.Title)
            .HasConversion(title => title.Value, value => TaskTitle.Create(value))
            .HasMaxLength(TaskTitle.MaxLength);
        builder.Property(task => task.Description)
            .HasConversion(text => text.Value, value => MarkdownText.Create(value, TaskItem.DescriptionMaxLength))
            .HasMaxLength(TaskItem.DescriptionMaxLength);
        builder.Property(task => task.DescriptionPreview).HasMaxLength(DescriptionPreview.MaxLength);
        builder.Property(task => task.Priority)
            .HasConversion<SnakeCaseEnumConverter<TaskPriority>>()
            .HasMaxLength(SnakeCaseEnumConverter<TaskPriority>.MaxLength);

        // Byte-wise, like the code compares keys (architecture: Ordering algorithm).
        builder.Property(task => task.OrderKey)
            .HasConversion(key => key.Value, value => OrderKey.Parse(value))
            .HasMaxLength(OrderKey.StorageMaxLength)
            .UseCollation("C");

        builder.HasOne<Project>().WithMany().HasForeignKey(task => task.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Column>().WithMany().HasForeignKey(task => task.ColumnId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(task => task.CreatedBy).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(task => task.DeletedBy).OnDelete(DeleteBehavior.Restrict);

        // The hourly purge finds what went to the trash long enough ago (architecture: Background jobs).
        builder.HasIndex(task => task.DeletedAt).HasFilter("deleted_at IS NOT NULL");

        // Over every row, trash and archive included, so their places and numbers stay reserved.
        builder.HasIndex(task => new { task.ColumnId, task.OrderKey }).IsUnique();
        builder.HasIndex(task => new { task.ProjectId, task.Number }).IsUnique();

        // The soft-delete filter of tasks also looks at their column, so it is set up in FloweDbContext.

        // A list of its own, loaded only when a use case needs it (architecture: Hot paths and bulk changes).
        builder.HasMany(task => task.Assignees).WithOne().HasForeignKey(assignee => assignee.TaskId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(task => task.Assignees).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(task => task.Tags).WithOne().HasForeignKey(row => row.TaskId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(task => task.Tags).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class TaskAssigneeConfiguration : IEntityTypeConfiguration<TaskAssignee>
{
    public void Configure(EntityTypeBuilder<TaskAssignee> builder)
    {
        builder.ToTable("task_assignees");
        builder.HasKey(assignee => new { assignee.TaskId, assignee.UserId });
        builder.HasOne<User>().WithMany().HasForeignKey(assignee => assignee.UserId).OnDelete(DeleteBehavior.Restrict);

        // Removing a member's assignments finds them by user (requirements §7.4).
        builder.HasIndex(assignee => assignee.UserId);
    }
}
