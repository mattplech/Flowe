// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Integration.Tests.TestHost;
using Npgsql;

namespace Flowe.Integration.Tests.Persistence;

/// <summary>
/// The database's init scripts let the superuser sign in only from inside its container, so its
/// password, even the development default, protects nothing the network can reach (ADR 0033).
/// </summary>
public sealed class SuperuserTests(PostgresServer postgres)
{
    [Fact]
    public async Task The_superuser_cannot_sign_in_over_the_network()
    {
        var connectionString = new NpgsqlConnectionStringBuilder
        {
            Host = postgres.Host,
            Port = postgres.Port,
            Database = "postgres",
            Username = PostgresServer.Superuser,
            Password = PostgresServer.SuperuserPassword,
        }.ConnectionString;
        await using var connection = new NpgsqlConnection(connectionString);

        var exception = await Should.ThrowAsync<PostgresException>(
            () => connection.OpenAsync(TestContext.Current.CancellationToken));

        exception.SqlState.ShouldBe(PostgresErrorCodes.InvalidAuthorizationSpecification);
    }
}
