// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Flowe.Infrastructure.Persistence;

/// <summary>The one EF Core context. Mapping is configured in Infrastructure, never in Domain (ADR 0005).</summary>
public sealed class FloweDbContext(DbContextOptions<FloweDbContext> options) : DbContext(options)
{
    /// <summary>Options for a context on the given connection pool, configured like every other context.</summary>
    internal static DbContextOptions<FloweDbContext> CreateOptions(NpgsqlDataSource dataSource)
    {
        var builder = new DbContextOptionsBuilder<FloweDbContext>();
        Configure(builder, dataSource);
        return builder.Options;
    }

    /// <summary>
    /// The one place that configures the provider. The runtime pool and the owner's connection at
    /// startup both use it, so migrations and requests see exactly the same model.
    /// </summary>
    internal static void Configure(DbContextOptionsBuilder builder, NpgsqlDataSource dataSource) =>
        builder
            .UseNpgsql(dataSource)
            .UseSnakeCaseNamingConvention();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FloweDbContext).Assembly);
}
