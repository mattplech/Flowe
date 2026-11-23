// SPDX-License-Identifier: AGPL-3.0-or-later

using Npgsql;

namespace Flowe.Infrastructure.Persistence;

/// <summary>
/// The connection pool that serves requests, signed in as the runtime role. Its password is
/// created at every start, so the pool exists only once <see cref="DatabaseInitializer"/> has run.
/// </summary>
internal sealed class RuntimeDataSource : IAsyncDisposable
{
    private NpgsqlDataSource? _dataSource;

    public NpgsqlDataSource DataSource =>
        _dataSource ?? throw new InvalidOperationException(
            "The database hasn't been initialized. The app must initialize it before serving requests.");

    public void Open(NpgsqlDataSource dataSource)
    {
        if (Interlocked.CompareExchange(ref _dataSource, dataSource, null) is not null)
        {
            throw new InvalidOperationException("The runtime connection pool is already open.");
        }
    }

    public ValueTask DisposeAsync() => _dataSource?.DisposeAsync() ?? ValueTask.CompletedTask;
}
