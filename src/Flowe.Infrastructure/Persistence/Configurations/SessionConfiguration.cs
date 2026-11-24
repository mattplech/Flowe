// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Sessions;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

internal sealed class SessionConfiguration : IEntityTypeConfiguration<Session>
{
    /// <summary>Tokens and their hashes are 256 bits in URL-safe Base64: 43 characters.</summary>
    private const int TokenLength = 43;

    public void Configure(EntityTypeBuilder<Session> builder)
    {
        builder.ToTable("user_sessions");
        builder.HasKey(session => session.Id);
        builder.Property(session => session.Id).ValueGeneratedNever();
        builder.Property(session => session.TokenHash).HasMaxLength(TokenLength);
        builder.Property(session => session.CsrfToken).HasMaxLength(TokenLength);
        builder.Property(session => session.DeviceDescription).HasMaxLength(Session.DeviceDescriptionMaxLength);

        builder.HasIndex(session => session.TokenHash).IsUnique();
        builder.HasIndex(session => session.ExpiresAt);
        builder.HasOne<User>().WithMany().HasForeignKey(session => session.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
