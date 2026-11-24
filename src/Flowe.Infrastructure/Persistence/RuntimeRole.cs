// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// The database role that serves requests (ADR 0005). It reads and writes data but owns no table,
/// so an SQL injection or a bug can't change the schema, disable a trigger or truncate a table.
/// It is named after the database (ADR 0032), so installations and test databases that share a
/// PostgreSQL server never reset each other's role.
/// </summary>
internal static class RuntimeRole
{
    /// <summary>
    /// Idempotent and run after every migration, so tables that a migration adds are covered at
    /// once. A new role gets PostgreSQL's defaults: not a superuser, no CREATEDB, no CREATEROLE.
    /// </summary>
    private static readonly FormattableString SetUpScript = $"""
        DO $$
        DECLARE
            runtime_role text := current_setting('flowe.runtime_role');
        BEGIN
            IF NOT EXISTS (SELECT FROM pg_roles WHERE rolname = runtime_role) THEN
                EXECUTE format('CREATE ROLE %I LOGIN', runtime_role);
            END IF;
            EXECUTE format('ALTER ROLE %I WITH LOGIN PASSWORD %L',
                runtime_role, current_setting('flowe.runtime_role_password'));

            EXECUTE format('GRANT USAGE ON SCHEMA public TO %I', runtime_role);
            EXECUTE format('GRANT SELECT, INSERT, UPDATE, DELETE ON ALL TABLES IN SCHEMA public TO %I', runtime_role);
            EXECUTE format('GRANT USAGE, SELECT, UPDATE ON ALL SEQUENCES IN SCHEMA public TO %I', runtime_role);

            -- Applying migrations is the owner's job. The runtime role only reads which ones were
            -- applied, for the health check.
            IF to_regclass('public."__EFMigrationsHistory"') IS NOT NULL THEN
                EXECUTE format('REVOKE INSERT, UPDATE, DELETE ON "__EFMigrationsHistory" FROM %I', runtime_role);
            END IF;

            -- The audit log is append-only. Its trigger refuses deletes of recent entries as well,
            -- and only the table's owner could disable the trigger (ADR 0027).
            IF to_regclass('public.audit_log') IS NOT NULL THEN
                EXECUTE format('REVOKE UPDATE ON audit_log FROM %I', runtime_role);
            END IF;

            -- The one settings row is the owner's to create. The runtime role changes only the
            -- columns the app itself changes; the log retention periods will stay the owner's.
            IF to_regclass('public.system_settings') IS NOT NULL THEN
                EXECUTE format('REVOKE INSERT, UPDATE, DELETE ON system_settings FROM %I', runtime_role);
                EXECUTE format('GRANT UPDATE (setup_completed_at) ON system_settings TO %I', runtime_role);
            END IF;
        END
        $$
        """;

    public static string NameFor(string database) => $"{database}_app";

    /// <summary>256 random bits. The password exists only in the app's memory and changes at every start.</summary>
    public static string CreatePassword() => Convert.ToHexString(RandomNumberGenerator.GetBytes(32));

    /// <summary>
    /// Creates the role if needed, gives it the new password and applies the grants, in one
    /// transaction on the owner's connection.
    /// </summary>
    public static async Task SetUpAsync(
        FloweDbContext ownerContext,
        string role,
        string password,
        CancellationToken cancellationToken)
    {
        var database = ownerContext.Database;
        await using var transaction = await database.BeginTransactionAsync(cancellationToken);

        // CREATE ROLE and ALTER ROLE take no parameters, so the role name and the password travel
        // as parameters of set_config instead. The script reads them back and quotes them with
        // format(), so no SQL is ever built from them.
        await database.ExecuteSqlAsync(
            $"""
            SELECT set_config('flowe.runtime_role', {role}, true),
                   set_config('flowe.runtime_role_password', {password}, true)
            """,
            cancellationToken);
        await database.ExecuteSqlAsync(SetUpScript, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
