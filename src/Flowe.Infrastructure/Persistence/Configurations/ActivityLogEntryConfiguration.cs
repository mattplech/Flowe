// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Logs;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

/// <summary>
/// The project reference and its index, <c>(project_id, occurred_at, id)</c>, arrive with the first
/// project data (architecture: Activity log).
/// </summary>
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
        builder.Property(entry => entry.Changes).HasColumnType("jsonb");

        builder.HasIndex(entry => new { entry.TaskId, entry.OccurredAt, entry.Id });
    }
}
