// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.EntityFrameworkCore.Design;
using Npgsql;

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// Lets <c>dotnet ef</c> build the model without starting the app, whose connection pool exists
/// only after startup. Generating a migration never connects, so the address is a placeholder.
/// </summary>
internal sealed class DesignTimeFloweDbContextFactory : IDesignTimeDbContextFactory<FloweDbContext>
{
    public FloweDbContext CreateDbContext(string[] args) =>
        new(FloweDbContext.CreateOptions(NpgsqlDataSource.Create("Host=localhost")));
}
