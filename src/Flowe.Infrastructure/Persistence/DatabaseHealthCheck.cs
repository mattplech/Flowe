// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Flowe.Infrastructure.Persistence;

/// <summary>Healthy when the database is reachable and every migration has been applied (architecture: Deployment and operations).</summary>
internal sealed class DatabaseHealthCheck(FloweDbContext db) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        if (!await db.Database.CanConnectAsync(cancellationToken))
        {
            return HealthCheckResult.Unhealthy("The database isn't reachable.");
        }

        var pendingMigrations = await db.Database.GetPendingMigrationsAsync(cancellationToken);
        return pendingMigrations.Any()
            ? HealthCheckResult.Unhealthy("Migrations are pending.")
            : HealthCheckResult.Healthy();
    }
}
