// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Actors;
using Flowe.Application.Logs;
using Flowe.Domain.Projects;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

/// <summary>
/// No foreign keys, so entries survive account anonymization unchanged (ADR 0027). A trigger,
/// created by the migration, refuses every change and deletion.
/// </summary>
internal sealed class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    /// <summary>Token and connection names have the same limit (architecture: Limits).</summary>
    private const int ClientNameMaxLength = 64;

    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("audit_log");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.Id).ValueGeneratedNever();
        builder.Property(entry => entry.ActorChannel)
            .HasConversion<SnakeCaseEnumConverter<AccessChannel>>()
            .HasMaxLength(SnakeCaseEnumConverter<AccessChannel>.MaxLength);
        builder.Property(entry => entry.ActorClientName).HasMaxLength(ClientNameMaxLength);
        builder.Property(entry => entry.UserAgent).HasMaxLength(AuditLogEntry.UserAgentMaxLength);
        builder.Property(entry => entry.Action).HasMaxLength(AuditLogEntry.ActionMaxLength);
        builder.Property(entry => entry.TargetUsername).HasMaxLength(Username.MaxLength);
        builder.Property(entry => entry.TargetProjectKey).HasMaxLength(ProjectKey.MaxLength);
        builder.Property(entry => entry.TargetProjectName).HasMaxLength(ProjectName.MaxLength);
        builder.Property(entry => entry.Changes).HasColumnType("jsonb");

        builder.HasIndex(entry => new { entry.OccurredAt, entry.Id });
        builder.HasIndex(entry => entry.ActorUserId);
        builder.HasIndex(entry => entry.TargetUserId);
    }
}
