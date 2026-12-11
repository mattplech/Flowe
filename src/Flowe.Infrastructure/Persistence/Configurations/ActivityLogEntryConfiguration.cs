// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

/// <summary>Entries are deleted together with their project (requirements §10.1).</summary>
internal sealed class ActivityLogEntryConfiguration : IEntityTypeConfiguration<ActivityLogEntry>
{
    private const int ClientNameMaxLength = 64;

    public void Configure(EntityTypeBuilder<ActivityLogEntry> builder)
    {
        builder.ToTable("activity_log");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.ActorChannel)
            .HasConversion<SnakeCaseEnumConverter<AccessChannel>>()
            .HasMaxLength(SnakeCaseEnumConverter<AccessChannel>.MaxLength);
        builder.Property(entry => entry.ActorClientName).HasMaxLength(ClientNameMaxLength);
        builder.Property(entry => entry.Action).HasMaxLength(ActivityLogEntry.ActionMaxLength);
        builder.Property(entry => entry.TargetType).HasMaxLength(ActivityLogEntry.TargetTypeMaxLength);
        builder.Property(entry => entry.TargetLabel).HasMaxLength(ActivityLogEntry.TargetLabelMaxLength);
        builder.Property(entry => entry.TaskTitle).HasMaxLength(ActivityLogEntry.TargetLabelMaxLength);
        builder.Property(entry => entry.Changes).HasColumnType("jsonb");

        builder.HasOne<Project>().WithMany().HasForeignKey(entry => entry.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(entry => new { entry.ProjectId, entry.OccurredAt, entry.Id });
        builder.HasIndex(entry => new { entry.TaskId, entry.OccurredAt, entry.Id });
    }
}
