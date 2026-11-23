// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>A started app with a database of its own, shared by the tests of one class.</summary>
public sealed class FloweApp(PostgresServer postgres) : IAsyncLifetime
{
    private FloweAppFactory? _factory;

    public string DatabaseName { get; private set; } = "";

    private FloweAppFactory Factory =>
        _factory ?? throw new InvalidOperationException("The app hasn't been started.");

    public async ValueTask InitializeAsync()
    {
        DatabaseName = await postgres.CreateDatabaseAsync();
        _factory = new FloweAppFactory(postgres.SettingsFor(DatabaseName));
        _factory.StartServer();
    }

    public HttpClient CreateClient() => Factory.CreateClient();

    /// <summary>Runs a query on the app's own connection pool, as the role that serves requests.</summary>
    public async Task<T> QueryAsAppAsync<T>(Func<FloweDbContext, Task<T>> query)
    {
        await using var scope = Factory.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<FloweDbContext>());
    }

    /// <summary>Runs a statement on the app's own connection pool, as the role that serves requests.</summary>
    public Task<int> ExecuteAsAppAsync(FormattableString sql) =>
        QueryAsAppAsync(db => db.Database.ExecuteSqlAsync(sql, TestContext.Current.CancellationToken));

    public async ValueTask DisposeAsync()
    {
        if (_factory is not null)
        {
            await _factory.DisposeAsync();
        }
    }
}
