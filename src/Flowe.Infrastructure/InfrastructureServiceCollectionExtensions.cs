// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Accounts;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Boards;
using Flowe.Application.Columns;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Common.Persistence;
using Flowe.Application.Common.RateLimiting;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Security;
using Flowe.Application.Common.Work;
using Flowe.Application.Files;
using Flowe.Application.Invites;
using Flowe.Application.Logs;
using Flowe.Application.Members;
using Flowe.Application.Projects;
using Flowe.Application.Registration;
using Flowe.Application.Setup;
using Flowe.Application.Tags;
using Flowe.Application.Tasks;
using Flowe.Application.Trash;
using Flowe.Application.Users;
using Flowe.Infrastructure.Accounts;
using Flowe.Infrastructure.Files;
using Flowe.Infrastructure.Jobs;
using Flowe.Infrastructure.Persistence;
using Flowe.Infrastructure.Persistence.Repositories;
using Flowe.Infrastructure.Projects;
using Flowe.Infrastructure.RateLimiting;
using Flowe.Infrastructure.Registration;
using Flowe.Infrastructure.Requests;
using Flowe.Infrastructure.Security;
using Flowe.Infrastructure.Tasks;
using Flowe.Infrastructure.Work;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
        services.AddOptions<ProjectLimitOptions>().Bind(configuration).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton(serviceProvider => new ProjectLimits(
            serviceProvider.GetRequiredService<IOptions<ProjectLimitOptions>>().Value.MaxOwnedProjectsPerUser));
        services.AddOptions<RegistrationOptions>().Bind(configuration).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton(serviceProvider => new RegistrationSettings(
            serviceProvider.GetRequiredService<IOptions<RegistrationOptions>>().Value.Mode));
        services.AddOptions<TaskLimitOptions>().Bind(configuration).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton(serviceProvider => new TaskLimits(
            serviceProvider.GetRequiredService<IOptions<TaskLimitOptions>>().Value.MaxTasksPerProject));

        services.AddOptions<FileStorageOptions>().Bind(configuration).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton(serviceProvider => new FileLimits(
            serviceProvider.GetRequiredService<IOptions<FileStorageOptions>>().Value.MaxAvatarSizeMb * 1024L * 1024L));
        services.AddSingleton<IFileStorage>(serviceProvider => new VolumeFileStorage(
            FilesDirectory.Resolve(serviceProvider.GetRequiredService<IOptions<FileStorageOptions>>().Value, configuration)));
        services.AddSingleton<IImageProcessor, SkiaImageProcessor>();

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
        services.AddScoped<ActivityLog>();
        services.AddScoped<IActivityLog>(serviceProvider => serviceProvider.GetRequiredService<ActivityLog>());
        services.AddScoped<IActivityLogReader, ActivityLogReader>();
        services.AddScoped<IProjectRepository, ProjectRepository>();
        services.AddScoped<IProjectReader, ProjectReader>();
        services.AddScoped<IProjectAccessReader, ProjectAccessReader>();
        services.AddScoped<IMemberReader, MemberReader>();
        services.AddScoped<IColumnRepository, ColumnRepository>();
        services.AddScoped<IBoardReader, BoardReader>();
        services.AddScoped<IProjectUserStates, ProjectUserStates>();
        services.AddScoped<IColumnSortModes, ColumnSortModes>();
        services.AddScoped<ITaskRepository, TaskRepository>();
        services.AddScoped<ITaskReader, TaskReader>();
        services.AddScoped<ITagRepository, TagRepository>();
        services.AddScoped<ITagReader, TagReader>();
        services.AddScoped<ITrashReader, TrashReader>();
        services.AddScoped<ITrashRepository, TrashRepository>();
        services.AddScoped<IInviteLinkRepository, InviteLinkRepository>();
        services.AddScoped<IInviteReader, InviteReader>();
        services.AddScoped<IUserReader, UserReader>();
        services.AddScoped<IStoredFileRepository, StoredFileRepository>();
        services.AddScoped<IFileReader, FileReader>();

        services.AddScoped<IAccountCredentials, AccountCredentials>();
        services.AddSingleton<IPasswordHasher<Account>, PasswordHasher<Account>>();
        services.AddSingleton<PasswordDecoy>();
        services.AddSingleton<IPasswordStrength, ZxcvbnPasswordStrength>();
        services.AddSingleton<IDeviceDescriber, DeviceDescriber>();
        services.AddSingleton<ISecretGenerator, SecretGenerator>();
        services.AddSingleton<IRateLimiter, InMemoryRateLimiter>();
        services.AddSingleton<IWorkLimiter, WorkLimiter>();
        services.AddSingleton<IRequestRunner, ScopedRequestRunner>();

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
