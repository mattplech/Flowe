// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Columns;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

internal sealed class ProjectUserStateConfiguration : IEntityTypeConfiguration<ProjectUserState>
{
    public void Configure(EntityTypeBuilder<ProjectUserState> builder)
    {
        builder.ToTable("project_user_states");
        builder.HasKey(state => new { state.ProjectId, state.UserId });
        builder.HasIndex(state => state.UserId);

        // The row belongs to the membership: fk_project_user_states_project_members, a foreign key
        // on (project_id, user_id) to project_members that cascades, made by the PersonalProjectState
        // migration. EF Core can't map it, because memberships are owned by the project.
    }
}

internal sealed class ColumnSortPreferenceConfiguration : IEntityTypeConfiguration<ColumnSortPreference>
{
    public void Configure(EntityTypeBuilder<ColumnSortPreference> builder)
    {
        builder.ToTable("column_sort_modes");
        builder.HasKey(preference => new { preference.ColumnId, preference.UserId });
        builder.Property(preference => preference.Mode)
            .HasConversion<SnakeCaseEnumConverter<TaskSortMode>>()
            .HasMaxLength(SnakeCaseEnumConverter<TaskSortMode>.MaxLength);
        builder.HasOne<Column>().WithMany().HasForeignKey(preference => preference.ColumnId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<User>().WithMany().HasForeignKey(preference => preference.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(preference => preference.UserId);
    }
}
