// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Invites;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

/// <summary>
/// Users are anonymized rather than deleted (requirements §6.9), so the links keep pointing to
/// their creators and users.
/// </summary>
internal sealed class InviteLinkConfiguration : IEntityTypeConfiguration<InviteLink>
{
    /// <summary>Tokens and their hashes are 256 bits in URL-safe Base64: 43 characters.</summary>
    private const int TokenLength = 43;

    public void Configure(EntityTypeBuilder<InviteLink> builder)
    {
        builder.ToTable("invite_links");
        builder.HasKey(link => link.Id);
        builder.Property(link => link.Id).ValueGeneratedNever();
        builder.Property(link => link.TokenHash).HasMaxLength(TokenLength);
        builder.Ignore(link => link.IsUsed);

        builder.HasIndex(link => link.TokenHash).IsUnique();
        builder.HasIndex(link => link.ExpiresAt);
        builder.HasOne<User>().WithMany().HasForeignKey(link => link.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<User>().WithMany().HasForeignKey(link => link.UsedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
