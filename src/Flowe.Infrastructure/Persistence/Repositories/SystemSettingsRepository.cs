// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Setup;
using Flowe.Domain.Settings;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Infrastructure.Persistence.Repositories;

internal sealed class SystemSettingsRepository(FloweDbContext db, UnitOfWork unitOfWork) : ISystemSettingsRepository
{
    /// <summary>The key of the setup lock: "FloweSet" in ASCII, so it is recognisable in pg_locks.</summary>
    private const long SetupLockKey = 0x466C6F7765536574;

    public async Task<bool> IsSetupCompletedAsync(CancellationToken cancellationToken) =>
        await db.SystemSettings.AsNoTracking()
            .Select(settings => settings.SetupCompletedAt)
            .SingleAsync(cancellationToken) is not null;

    /// <summary>
    /// Setup takes a transaction-scoped advisory lock rather than a row lock: it is the only
    /// operation that takes it, and it takes no other lock, so it stays outside the row lock order
    /// (architecture: Concurrency).
    /// </summary>
    public async Task<SystemSettings> GetForSetupAsync(CancellationToken cancellationToken)
    {
        await unitOfWork.EnsureTransactionAsync(cancellationToken);
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({SetupLockKey})", cancellationToken);
        return await db.SystemSettings.SingleAsync(cancellationToken);
    }
}
