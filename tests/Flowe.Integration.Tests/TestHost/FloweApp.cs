// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Application.Setup;
using Flowe.Infrastructure.Persistence;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// A started app with a database of its own, shared by the tests of one class. The database is a
/// copy of the migrated template, so the app starts in setup mode; <see cref="EnsureSetUpAsync"/>
/// completes setup with <see cref="SuperAdmin"/>.
/// </summary>
public class FloweApp(PostgresServer postgres) : IAsyncLifetime
{
    public static readonly TestUser SuperAdmin = new("jana", "Jana Nováková", "correct horse battery staple");

    private readonly SemaphoreSlim _setupLock = new(1, 1);
    private FloweAppFactory? _factory;
    private bool _setUp;

    public string DatabaseName { get; private set; } = "";

    public IServiceProvider Services => Factory.Services;

    /// <summary>Where this app keeps its files.</summary>
    public string FilesDirectory => Factory.FilesDirectory;

    /// <summary>Settings on top of the defaults, for fixtures that need other limits.</summary>
    protected virtual IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>();

    /// <summary>A clock to replace the system clock with, for fixtures that fast-forward time.</summary>
    protected virtual TimeProvider? Clock => null;

    /// <summary>Services to replace, for fixtures that read what the app logs.</summary>
    protected virtual void ConfigureServices(IServiceCollection services)
    {
    }

    private FloweAppFactory Factory =>
        _factory ?? throw new InvalidOperationException("The app hasn't been started.");

    public async ValueTask InitializeAsync()
    {
        DatabaseName = await postgres.CreateDatabaseAsync();
        var settings = new Dictionary<string, string>(postgres.SettingsFor(DatabaseName));
        foreach (var (key, value) in Settings)
        {
            settings[key] = value;
        }

        _factory = new FloweAppFactory(settings, Clock, ConfigureServices);
        _factory.StartServer();
    }

    /// <summary>
    /// A browser of its own: it talks to the app at its public HTTPS address, keeps cookies, and
    /// sends <c>Origin</c> like a browser does.
    /// </summary>
    public Browser CreateBrowser() => new(CreateClient());

    /// <param name="handleCookies">False for a client whose cookies the test sets itself, such as a replayed one.</param>
    /// <param name="address">Where the client thinks Flowe is; the public URL unless a test asks for another host or scheme.</param>
    /// <param name="sender">The address its requests come from, such as a proxy's; <see cref="SenderAddress.Default"/> otherwise.</param>
    public HttpClient CreateClient(bool handleCookies = true, Uri? address = null, IPAddress? sender = null)
    {
        var client = Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = address ?? FloweAppFactory.PublicUrl,
            AllowAutoRedirect = false,
            HandleCookies = handleCookies,
        });
        if (sender is not null)
        {
            client.DefaultRequestHeaders.Add(SenderAddress.Header, sender.ToString());
        }

        return client;
    }

    /// <summary>A fresh setup code, as the operator would read it from the log.</summary>
    public string EnterSetupMode() => Services.GetRequiredService<SetupMode>().Enter();

    /// <summary>Completes setup with <see cref="SuperAdmin"/>, once per app; later calls do nothing.</summary>
    public async Task EnsureSetUpAsync()
    {
        await _setupLock.WaitAsync();
        try
        {
            if (_setUp)
            {
                return;
            }

            using var browser = CreateBrowser();
            using var response = await browser.CompleteSetupAsync(EnterSetupMode(), SuperAdmin);
            response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
            _setUp = true;
        }
        finally
        {
            _setupLock.Release();
        }
    }

    /// <summary>
    /// Adds an ordinary user with <see cref="SuperAdmin"/>'s password, straight into the database,
    /// which is faster than registering with an invite link (requirements §6.3) and hashes no
    /// password. Needs setup to be completed.
    /// </summary>
    public async Task<TestUser> CreateUserAsync(string username)
    {
        var user = new TestUser(username, $"Test {username}", SuperAdmin.Password);
        var id = Guid.NewGuid();
        await ExecuteAsAppAsync($"""
            INSERT INTO users (id, created_at, display_name, status, system_role, time_zone, username)
            SELECT {id}, created_at, {user.DisplayName}, status, 'user', time_zone, {username}
            FROM users WHERE username = {SuperAdmin.Username}
            """);
        await ExecuteAsAppAsync($"""
            INSERT INTO accounts (id, password_hash)
            SELECT {id}, accounts.password_hash FROM accounts JOIN users ON users.id = accounts.id
            WHERE users.username = {SuperAdmin.Username}
            """);
        await ExecuteAsAppAsync($"INSERT INTO username_claims (name, user_id) VALUES ({username}, {id})");
        return user;
    }

    /// <summary>
    /// Gives a user a system role, until granting roles exists (requirements §6.7). The role is
    /// written as the database stores it: <c>user</c>, <c>system_admin</c> or <c>super_admin</c>.
    /// </summary>
    public Task<int> SetSystemRoleAsync(TestUser user, string role) =>
        ExecuteAsAppAsync($"UPDATE users SET system_role = {role} WHERE username = {user.Username}");

    /// <summary>
    /// Makes a user a member of a project with a role straight away, faster than an invitation that
    /// the user accepts (requirements §7.4).
    /// </summary>
    public Task<int> AddMemberAsync(Guid projectId, TestUser user, Guid roleId) =>
        ExecuteAsAppAsync($"""
            INSERT INTO project_members (project_id, user_id, role_id, joined_at)
            SELECT {projectId}, id, {roleId}, now() FROM users WHERE username = {user.Username}
            """);

    /// <summary>The ID of the user with the username.</summary>
    public Task<Guid> UserIdAsync(string username) =>
        QueryAsAppAsync(db => db.Database
            .SqlQuery<Guid>($"SELECT id AS \"Value\" FROM users WHERE username = {username}")
            .SingleAsync(TestContext.Current.CancellationToken));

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

        _setupLock.Dispose();
        GC.SuppressFinalize(this);
    }
}
