// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Projects;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

/// <summary>The built-in roles are rows with fixed IDs, created by a migration (ADR 0003).</summary>
internal sealed class ProjectRoleConfiguration : IEntityTypeConfiguration<ProjectRole>
{
    private const int NameMaxLength = 32;

    public void Configure(EntityTypeBuilder<ProjectRole> builder)
    {
        builder.ToTable("project_roles");
        builder.HasKey(role => role.Id);
        builder.Property(role => role.Id).ValueGeneratedNever();
        builder.Property(role => role.Name).HasMaxLength(NameMaxLength);
        builder.PrimitiveCollection(role => role.Permissions)
            .ElementType(element => element
                .HasConversion<SnakeCaseEnumConverter<ProjectPermission>>()
                .HasMaxLength(SnakeCaseEnumConverter<ProjectPermission>.MaxLength));

        builder.HasData(ProjectRole.BuiltIn);
    }
}
