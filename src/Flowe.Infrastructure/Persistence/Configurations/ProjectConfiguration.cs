// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Common;
using Flowe.Domain.Projects;
using Flowe.Domain.Tags;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

internal sealed class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("projects");
        builder.HasKey(project => project.Id);
        builder.Property(project => project.Id).ValueGeneratedNever();
        builder.Property(project => project.Key)
            .HasConversion(key => key.Value, value => ProjectKey.Create(value))
            .HasMaxLength(ProjectKey.MaxLength);
        builder.Property(project => project.Name)
            .HasConversion(name => name.Value, value => ProjectName.Create(value))
            .HasMaxLength(ProjectName.MaxLength);
        builder.Property(project => project.Description)
            .HasConversion(text => text.Value, value => MarkdownText.Create(value, Project.DescriptionMaxLength))
            .HasMaxLength(Project.DescriptionMaxLength);
        builder.Property(project => project.Color)
            .HasConversion<SnakeCaseEnumConverter<PaletteColor>>()
            .HasMaxLength(SnakeCaseEnumConverter<PaletteColor>.MaxLength);

        // project_keys makes keys unique together with retired ones; this index is the project's own backstop.
        builder.HasIndex(project => project.Key).IsUnique();
        builder.HasOne<User>().WithMany().HasForeignKey(project => project.CreatedBy).OnDelete(DeleteBehavior.Restrict);

        builder.OwnsMany(project => project.Members, member =>
        {
            member.ToTable("project_members");
            member.WithOwner().HasForeignKey("ProjectId");
            member.HasKey("ProjectId", nameof(ProjectMember.UserId));
            member.HasOne<User>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Restrict);
            member.HasOne<ProjectRole>().WithMany().HasForeignKey(row => row.RoleId).OnDelete(DeleteBehavior.Restrict);
            member.HasIndex(row => row.UserId);

            // Exactly one Owner per project: the use cases keep it so, and the backstop (ADR 0007) is
            // the deferred exclusion constraint ck_project_members_one_owner, made by the
            // OwnershipTransfer migration. It is checked at commit, because an ownership transfer
            // changes two rows, and a partial unique index can't wait for the second.
        });
        builder.Navigation(project => project.Members).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(project => project.Invitations, invitation =>
        {
            invitation.ToTable("project_invitations");
            invitation.WithOwner().HasForeignKey("ProjectId");
            invitation.HasKey(row => row.Id);
            invitation.Property(row => row.Id).ValueGeneratedNever();
            invitation.HasOne<User>().WithMany().HasForeignKey(row => row.UserId).OnDelete(DeleteBehavior.Restrict);
            invitation.HasOne<User>().WithMany().HasForeignKey(row => row.InvitedBy).OnDelete(DeleteBehavior.Restrict);
            invitation.HasOne<ProjectRole>().WithMany().HasForeignKey(row => row.RoleId).OnDelete(DeleteBehavior.Restrict);

            // One pending invitation per user and project (requirements §7.4); the use cases keep it so, under the project's lock.
            invitation.HasIndex("ProjectId", nameof(ProjectInvitation.UserId)).IsUnique();
            invitation.HasIndex(row => row.UserId);
        });
        builder.Navigation(project => project.Invitations).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsMany(project => project.Tags, tag =>
        {
            tag.ToTable("project_tags");
            tag.WithOwner().HasForeignKey("ProjectId");
            tag.HasKey(row => row.Id);
            tag.Property(row => row.Id).ValueGeneratedNever();
            tag.Property(row => row.Name)
                .HasConversion(name => name.Value, value => TagName.Create(value))
                .HasMaxLength(TagName.MaxLength);
            tag.Property<string>(TagConfiguration.NameKey)
                .HasMaxLength(TagName.MaxLength)
                .HasComputedColumnSql("lower(name)", stored: true);
            tag.Property(row => row.Color)
                .HasConversion<SnakeCaseEnumConverter<PaletteColor>>()
                .HasMaxLength(SnakeCaseEnumConverter<PaletteColor>.MaxLength);

            // Names are unique within the project regardless of letter case (requirements §7.1).
            tag.HasIndex("ProjectId", TagConfiguration.NameKey).IsUnique();
        });
        builder.Navigation(project => project.Tags).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
