// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

internal sealed class UsernameClaimConfiguration : IEntityTypeConfiguration<UsernameClaim>
{
    public void Configure(EntityTypeBuilder<UsernameClaim> builder)
    {
        builder.ToTable("username_claims");
        builder.HasKey(claim => claim.Name);
        builder.Property(claim => claim.Name).HasMaxLength(Username.MaxLength);
        builder.HasOne<User>().WithMany().HasForeignKey(claim => claim.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
