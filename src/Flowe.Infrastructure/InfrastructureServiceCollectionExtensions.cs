// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Security;
using Flowe.Application.Common.Work;
using Flowe.Application.Logs;
using Flowe.Application.Setup;
using Flowe.Application.Users;
using Flowe.Infrastructure.Accounts;
using Flowe.Infrastructure.Jobs;
using Flowe.Infrastructure.Persistence;
using Flowe.Infrastructure.Persistence.Repositories;
using Flowe.Infrastructure.RateLimiting;
using Flowe.Infrastructure.Security;
using Flowe.Infrastructure.Work;
using Microsoft.AspNetCore.Identity;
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
        services.AddOptions<RateLimitOptions>().Bind(configuration).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<WorkLimitOptions>().Bind(configuration).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<PasswordStrengthOptions>().Bind(configuration).ValidateDataAnnotations().ValidateOnStart();

        DataProtectionKeys.Add(services, configuration);

        services.AddSingleton<RuntimeDataSource>();
        services.AddSingleton<DatabaseInitializer>();
        services.AddDbContext<FloweDbContext>((serviceProvider, builder) =>
            FloweDbContext.Configure(builder, serviceProvider.GetRequiredService<RuntimeDataSource>().DataSource));

        services.AddScoped<UnitOfWork>();
        services.AddScoped<IUnitOfWork>(serviceProvider => serviceProvider.GetRequiredService<UnitOfWork>());
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<ISessionRepository, SessionRepository>();
        services.AddScoped<ISessionReader, SessionReader>();
        services.AddScoped<ISystemSettingsRepository, SystemSettingsRepository>();
        services.AddScoped<IAuditLog, AuditLog>();
        services.AddScoped<IActivityLog, ActivityLog>();

        services.AddScoped<IAccountCredentials, AccountCredentials>();
        services.AddSingleton<IPasswordHasher<Account>, PasswordHasher<Account>>();
        services.AddSingleton<PasswordDecoy>();
        services.AddSingleton<IPasswordStrength, ZxcvbnPasswordStrength>();
        services.AddSingleton<IDeviceDescriber, DeviceDescriber>();
        services.AddSingleton<ISecretGenerator, SecretGenerator>();
        services.AddSingleton<IRateLimiter, InMemoryRateLimiter>();
        services.AddSingleton<IWorkLimiter, WorkLimiter>();

        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", timeout: HealthCheckTimeout);

        return services;
    }

    /// <summary>The job scheduler (ADR 0020). The OpenAPI document generator runs the app without it.</summary>
    public static IServiceCollection AddFloweBackgroundJobs(this IServiceCollection services) =>
        services.AddHostedService<JobScheduler>();

    /// <summary>
    /// Runs the database steps of the startup sequence: migrations, the runtime role and the
    /// connection pool. The app must call it before it serves requests.
    /// </summary>
    public static Task InitializeDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken) =>
        services.GetRequiredService<DatabaseInitializer>().InitializeAsync(cancellationToken);
}
