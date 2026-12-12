// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Logs;
using Flowe.Domain.Columns;
using Flowe.Domain.Files;
using Flowe.Domain.Invites;
using Flowe.Domain.Projects;
using Flowe.Domain.Sessions;
using Flowe.Domain.Settings;
using Flowe.Domain.Tags;
using Flowe.Domain.Tasks;
using Flowe.Domain.Users;
using Flowe.Infrastructure.Accounts;
using Flowe.Infrastructure.Persistence.Locking;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Flowe.Infrastructure.Persistence;

/// <summary>The one EF Core context. Mapping is configured in Infrastructure, never in Domain (ADR 0005).</summary>
public sealed class FloweDbContext(DbContextOptions<FloweDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<SystemSettings> SystemSettings => Set<SystemSettings>();

    public DbSet<AuditLogEntry> AuditLog => Set<AuditLogEntry>();

    public DbSet<ActivityLogEntry> ActivityLog => Set<ActivityLogEntry>();

    public DbSet<Project> Projects => Set<Project>();

    public DbSet<ProjectRole> ProjectRoles => Set<ProjectRole>();

    public DbSet<Column> Columns => Set<Column>();

    public DbSet<TaskItem> Tasks => Set<TaskItem>();

    public DbSet<TaskAssignee> TaskAssignees => Set<TaskAssignee>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<TaskTag> TaskTags => Set<TaskTag>();

    public DbSet<InviteLink> InviteLinks => Set<InviteLink>();

    public DbSet<StoredFile> Files => Set<StoredFile>();

    /// <summary>The locks of the command this context serves: one context per request (ADR 0007).</summary>
    public LockOrder LockOrder { get; } = new();

    internal DbSet<Account> Accounts => Set<Account>();

    internal DbSet<UsernameClaim> UsernameClaims => Set<UsernameClaim>();

    internal DbSet<ProjectKeyClaim> ProjectKeys => Set<ProjectKeyClaim>();

    internal DbSet<ProjectTaskCounter> ProjectTaskCounters => Set<ProjectTaskCounter>();

    internal DbSet<ProjectLastChange> ProjectLastChanges => Set<ProjectLastChange>();

    internal DbSet<ProjectUserState> ProjectUserStates => Set<ProjectUserState>();

    internal DbSet<ColumnSortPreference> ColumnSortPreferences => Set<ColumnSortPreference>();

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
            .UseSnakeCaseNamingConvention()
            .AddInterceptors(RowLockInterceptor.Instance);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FloweDbContext).Assembly);

        // A task is on the board only while neither it nor its column is in the trash: deleting a
        // column doesn't mark its tasks (ADR 0009). The subquery is filtered by the columns' own
        // filter, and switching the filter off by name switches off both.
        modelBuilder.Entity<TaskItem>().HasQueryFilter(
            SoftDelete.Filter,
            task => task.DeletedAt == null && Columns.Any(column => column.Id == task.ColumnId));
    }
}
