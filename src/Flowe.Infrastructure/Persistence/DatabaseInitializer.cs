// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// Prepares the database before the app serves requests (architecture: Deployment and
/// operations): connects as the owner role, applies migrations and sets up the runtime role,
/// then closes the owner's connections and opens the runtime pool.
/// </summary>
internal sealed partial class DatabaseInitializer(
    IOptions<DatabaseOptions> options,
    RuntimeDataSource runtimeDataSource,
    TimeProvider timeProvider,
    ILogger<DatabaseInitializer> logger)
{
    private static readonly TimeSpan FirstRetryDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan LongestRetryDelay = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan GiveUpAfter = TimeSpan.FromMinutes(2);

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var runtimeRole = RuntimeRole.NameFor(settings.Name);
        var runtimePassword = RuntimeRole.CreatePassword();

        await using (var owner = NpgsqlDataSource.Create(ConnectionString(settings, settings.Owner, settings.OwnerPassword)))
        {
            await WaitForDatabaseAsync(owner, cancellationToken);

            await using var ownerContext = new FloweDbContext(FloweDbContext.CreateOptions(owner));
            // EF reads the migrations history before it creates the history table. On an empty
            // database that query fails; EF ignores the failure, but PostgreSQL logs it as
            // "relation "__EFMigrationsHistory" does not exist". Creating the table first, with
            // EF's own CREATE TABLE IF NOT EXISTS, keeps the database log free of that error.
            await ownerContext.GetService<IHistoryRepository>().CreateIfNotExistsAsync(cancellationToken);
            await ownerContext.Database.MigrateAsync(cancellationToken);
            await RuntimeRole.SetUpAsync(ownerContext, runtimeRole, runtimePassword, cancellationToken);
        }

        runtimeDataSource.Open(NpgsqlDataSource.Create(ConnectionString(settings, runtimeRole, runtimePassword)));
        LogReady(logger, runtimeRole);
    }

    /// <summary>
    /// Flowe signs in with a password. Npgsql would otherwise first try GSSAPI (Kerberos)
    /// encryption, which needs a native library the image doesn't contain; every attempt would
    /// print "Cannot load library libgssapi_krb5.so.2" to the console. TLS isn't affected.
    /// </summary>
    private static string ConnectionString(DatabaseOptions settings, string username, string password) =>
        new NpgsqlConnectionStringBuilder
        {
            Host = settings.Host,
            Port = settings.Port,
            Database = settings.Name,
            Username = username,
            Password = password,
            GssEncryptionMode = GssEncryptionMode.Disable,
        }.ConnectionString;

    /// <summary>
    /// The database may still be starting, e.g. right after <c>docker compose up</c>. Connection
    /// failures are retried with growing delays; anything else, such as a wrong password, isn't.
    /// </summary>
    private async Task WaitForDatabaseAsync(NpgsqlDataSource owner, CancellationToken cancellationToken)
    {
        var giveUpAt = timeProvider.GetUtcNow() + GiveUpAfter;
        var delay = FirstRetryDelay;
        while (true)
        {
            try
            {
                await using var connection = await owner.OpenConnectionAsync(cancellationToken);
                return;
            }
            catch (NpgsqlException exception)
                when (exception.IsTransient && timeProvider.GetUtcNow() + delay < giveUpAt)
            {
                LogWaiting(logger, delay, exception);
                await Task.Delay(delay, timeProvider, cancellationToken);
                delay = delay * 2 < LongestRetryDelay ? delay * 2 : LongestRetryDelay;
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The database isn't available yet. Retrying in {Delay}.")]
    private static partial void LogWaiting(ILogger logger, TimeSpan delay, Exception exception);

    [LoggerMessage(Level = LogLevel.Information, Message = "The database is ready. Serving requests as role {RuntimeRole}.")]
    private static partial void LogReady(ILogger logger, string runtimeRole);
}
