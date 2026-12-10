// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Files;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

internal sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(user => user.Id);
        builder.Property(user => user.Id).ValueGeneratedNever();

        // Unique regardless of letter case through username_claims, together with old usernames.
        builder.Property(user => user.Username)
            .HasConversion(username => username.Value, value => Username.Create(value))
            .HasMaxLength(Username.MaxLength);
        builder.Property(user => user.DisplayName)
            .HasConversion(name => name.Value, value => DisplayName.Create(value))
            .HasMaxLength(DisplayName.MaxLength);
        builder.Property(user => user.TimeZone)
            .HasConversion(zone => zone.Value, value => TimeZoneId.Create(value))
            .HasMaxLength(TimeZoneId.MaxLength);
        builder.Property(user => user.SystemRole)
            .HasConversion<SnakeCaseEnumConverter<SystemRole>>()
            .HasMaxLength(SnakeCaseEnumConverter<SystemRole>.MaxLength);
        builder.Property(user => user.Status)
            .HasConversion<SnakeCaseEnumConverter<UserStatus>>()
            .HasMaxLength(SnakeCaseEnumConverter<UserStatus>.MaxLength);

        // One column per setting, named without a prefix: date_format, time_format, first_day_of_week.
        builder.ComplexProperty(user => user.Preferences, preferences =>
        {
            preferences.Property(value => value.DateFormat).HasColumnName("date_format")
                .HasConversion<SnakeCaseEnumConverter<DateFormat>>().HasMaxLength(SnakeCaseEnumConverter<DateFormat>.MaxLength);
            preferences.Property(value => value.TimeFormat).HasColumnName("time_format")
                .HasConversion<SnakeCaseEnumConverter<TimeFormat>>().HasMaxLength(SnakeCaseEnumConverter<TimeFormat>.MaxLength);
            preferences.Property(value => value.FirstDayOfWeek).HasColumnName("first_day_of_week")
                .HasConversion<SnakeCaseEnumConverter<FirstDayOfWeek>>().HasMaxLength(SnakeCaseEnumConverter<FirstDayOfWeek>.MaxLength);
        });

        // Removing an avatar's records clears these first, in the same transaction.
        builder.HasOne<StoredFile>().WithMany().HasForeignKey(user => user.AvatarFileId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<StoredFile>().WithMany().HasForeignKey(user => user.AvatarThumbnailFileId).OnDelete(DeleteBehavior.Restrict);
    }
}
