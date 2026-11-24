// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Persistence;
using Flowe.Infrastructure.Persistence.Locking;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Persistence;

/// <summary>ADR 0007: row locks in a fixed order, inside a transaction, with a lock timeout.</summary>
public sealed class RowLockTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task Locks_need_a_transaction() =>
        await Should.ThrowAsync<InvalidOperationException>(() => app.QueryAsAppAsync(db =>
            db.Users.ForNoKeyUpdate(LockLevel.User).ToListAsync(TestContext.Current.CancellationToken)));

    [Fact]
    public async Task Locks_are_taken_in_the_fixed_order() =>
        (await Should.ThrowAsync<InvalidOperationException>(() => app.QueryAsAppAsync(async db =>
        {
            await using var transaction = await db.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await db.Users.ForNoKeyUpdate(LockLevel.Task).ToListAsync(TestContext.Current.CancellationToken);
            return await db.Users.ForNoKeyUpdate(LockLevel.User).ToListAsync(TestContext.Current.CancellationToken);
        }))).Message.ShouldContain("ADR 0007");

    [Fact]
    public async Task A_lock_that_isnt_granted_in_time_makes_the_server_busy()
    {
        await app.QueryAsAppAsync(async holder =>
        {
            await using var held = await holder.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await holder.Users.ForNoKeyUpdate(LockLevel.User).ToListAsync(TestContext.Current.CancellationToken);

            await Should.ThrowAsync<ServerBusyException>(() => app.QueryAsAppAsync(async waiter =>
            {
                await using var waiting = await waiter.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
                await waiter.Database.ExecuteSqlAsync($"SET LOCAL lock_timeout = '100ms'", TestContext.Current.CancellationToken);
                return await waiter.Users.ForNoKeyUpdate(LockLevel.User).ToListAsync(TestContext.Current.CancellationToken);
            }));
            return 0;
        });
    }

    [Fact]
    public async Task Plain_reads_are_never_blocked_by_a_lock()
    {
        await app.QueryAsAppAsync(async holder =>
        {
            await using var held = await holder.Database.BeginTransactionAsync(TestContext.Current.CancellationToken);
            await holder.Users.ForNoKeyUpdate(LockLevel.User).ToListAsync(TestContext.Current.CancellationToken);

            var count = await app.QueryAsAppAsync(reader => reader.Users.CountAsync(TestContext.Current.CancellationToken));

            count.ShouldBe(1);
            return 0;
        });
    }
}
