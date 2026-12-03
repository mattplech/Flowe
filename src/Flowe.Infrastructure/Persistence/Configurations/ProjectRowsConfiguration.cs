// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

internal sealed class ProjectKeyClaimConfiguration : IEntityTypeConfiguration<ProjectKeyClaim>
{
    public void Configure(EntityTypeBuilder<ProjectKeyClaim> builder)
    {
        builder.ToTable("project_keys");
        builder.HasKey(claim => claim.Key);
        builder.Property(claim => claim.Key).HasMaxLength(ProjectKey.MaxLength);

        // The key outlives its project, retired, so it is never given out again.
        builder.HasOne<Project>().WithMany().HasForeignKey(claim => claim.ProjectId).OnDelete(DeleteBehavior.SetNull);
        builder.HasIndex(claim => claim.ProjectId).IsUnique();
    }
}

internal sealed class ProjectTaskCounterConfiguration : IEntityTypeConfiguration<ProjectTaskCounter>
{
    public void Configure(EntityTypeBuilder<ProjectTaskCounter> builder)
    {
        builder.ToTable("project_task_counters");
        builder.HasKey(counter => counter.ProjectId);
        builder.HasOne<Project>().WithOne().HasForeignKey<ProjectTaskCounter>(counter => counter.ProjectId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class ProjectLastChangeConfiguration : IEntityTypeConfiguration<ProjectLastChange>
{
    public void Configure(EntityTypeBuilder<ProjectLastChange> builder)
    {
        builder.ToTable("project_last_changes");
        builder.HasKey(change => change.ProjectId);
        builder.HasOne<Project>().WithOne().HasForeignKey<ProjectLastChange>(change => change.ProjectId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(change => change.ChangedAt);
    }
}
