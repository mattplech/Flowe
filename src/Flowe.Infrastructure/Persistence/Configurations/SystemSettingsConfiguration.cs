// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Flowe.Infrastructure.Persistence.Configurations;

/// <summary>
/// Exactly one row, which the migration creates as the owner. The runtime role may neither add a
/// second row nor delete it (architecture: Database roles).
/// </summary>
internal sealed class SystemSettingsConfiguration : IEntityTypeConfiguration<SystemSettings>
{
    public void Configure(EntityTypeBuilder<SystemSettings> builder)
    {
        builder.ToTable("system_settings", table =>
            table.HasCheckConstraint("ck_system_settings_single_row", $"id = {SystemSettings.SingletonId}"));
        builder.HasKey(settings => settings.Id);
        builder.Property(settings => settings.Id).ValueGeneratedNever();
        builder.HasData(new { Id = SystemSettings.SingletonId });
    }
}
