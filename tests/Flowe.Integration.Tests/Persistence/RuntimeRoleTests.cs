// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Flowe.Integration.Tests.Persistence;

/// <summary>
/// The app serves requests with a role that can read and write data but not change the schema
/// (architecture: Database roles). The role is named after the database (ADR 0032).
/// </summary>
public sealed class RuntimeRoleTests(FloweApp app) : IClassFixture<FloweApp>
{
    [Fact]
    public async Task The_app_serves_requests_as_the_runtime_role_of_its_database()
    {
        var role = await app.QueryAsAppAsync(db => db.Database
            .SqlQuery<string>($"SELECT current_user AS \"Value\"")
            .SingleAsync(TestContext.Current.CancellationToken));

        role.ShouldBe($"{app.DatabaseName}_app");
    }

    [Fact]
    public async Task The_runtime_role_has_no_administrative_attributes()
    {
        var attributes = await app.QueryAsAppAsync(db => db.Database
            .SqlQuery<RoleAttributes>(
                $"SELECT rolsuper AS superuser, rolcreatedb AS create_database, rolcreaterole AS create_role FROM pg_roles WHERE rolname = current_user")
            .SingleAsync(TestContext.Current.CancellationToken));

        attributes.ShouldBe(new RoleAttributes(Superuser: false, CreateDatabase: false, CreateRole: false));
    }

    [Fact]
    public async Task The_runtime_role_cannot_create_tables() =>
        await ShouldBeRefusedAsync($"CREATE TABLE intruder (id int)");

    [Fact]
    public async Task The_runtime_role_cannot_rewrite_the_migration_history() =>
        await ShouldBeRefusedAsync($"DELETE FROM \"__EFMigrationsHistory\"");

    [Fact]
    public async Task The_runtime_role_cannot_empty_tables() =>
        await ShouldBeRefusedAsync($"TRUNCATE \"__EFMigrationsHistory\"");

    private async Task ShouldBeRefusedAsync(FormattableString sql)
    {
        var exception = await Should.ThrowAsync<PostgresException>(() => app.ExecuteAsAppAsync(sql));
        exception.SqlState.ShouldBe(PostgresErrorCodes.InsufficientPrivilege);
    }

    private sealed record RoleAttributes(bool Superuser, bool CreateDatabase, bool CreateRole);
}
