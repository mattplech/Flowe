// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Flowe.Infrastructure;

public static class InfrastructureServiceCollectionExtensions
{
    private static readonly TimeSpan HealthCheckTimeout = TimeSpan.FromSeconds(5);

    public static IServiceCollection AddFloweInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        // Validated when the database is initialized, which is the first use. The OpenAPI document
        // generator runs the app without a database, so it must not ask for these settings.
        services.AddOptions<DatabaseOptions>()
            .Bind(configuration)
            .ValidateDataAnnotations();

        services.AddSingleton<RuntimeDataSource>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddDbContext<FloweDbContext>((serviceProvider, builder) =>
            FloweDbContext.Configure(builder, serviceProvider.GetRequiredService<RuntimeDataSource>().DataSource));

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", timeout: HealthCheckTimeout);

        return services;
    }

    /// <summary>
    /// Runs the database steps of the startup sequence: migrations, the runtime role and the
    /// connection pool. The app must call it before it serves requests.
    /// </summary>
    public static Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken) =>
        services.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);
}
