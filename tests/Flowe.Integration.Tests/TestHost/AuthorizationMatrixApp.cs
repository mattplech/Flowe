// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Text.Json;
using Flowe.Application.Common.Security;
using Flowe.Domain.Projects;
using Flowe.Domain.Sessions;
using Flowe.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// The app the generated authorization tests run against (ADR 0024, layer 3): open registration,
/// so registering needs no invite link, and per-user limits too high to interfere. It holds one
/// project with a user of every project role, a System Admin and the Super Admin, and makes a
/// session for any of them in a moment, without hashing a password.
/// </summary>
public sealed class AuthorizationMatrixApp(PostgresServer postgres) : FloweApp(postgres)
{
    public const string SessionCookie = "__Host-flowe_session";

    private readonly SemaphoreSlim _worldLock = new(1, 1);
    private Browser? _owner;
    private Browser? _superAdmin;

    public string ProjectKey { get; private set; } = "";

    /// <summary>The board's first and second columns, To Do and In Progress.</summary>
    public (Guid First, Guid Second) Columns { get; private set; }

    /// <summary>Signed in as the project's Owner, to create what a case works on.</summary>
    public Browser Owner => _owner ?? throw new InvalidOperationException("The world hasn't been built.");

    /// <summary>Signed in as the Super Admin, to create the invite links cases revoke.</summary>
    public Browser SuperAdminBrowser => _superAdmin ?? throw new InvalidOperationException("The world hasn't been built.");

    protected override IReadOnlyDictionary<string, string> Settings { get; } = new Dictionary<string, string>
    {
        ["FLOWE_REGISTRATION"] = "open",
        ["FLOWE_RATE_LIMIT_WRITES_BURST"] = "100000",
        ["FLOWE_RATE_LIMIT_BOARD_LOADS_PER_MINUTE"] = "100000",
        ["FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_MINUTE"] = "100000",
        ["FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_DAY"] = "100000",
        ["FLOWE_RATE_LIMIT_CREDENTIAL_CREATIONS_PER_HOUR"] = "100000",
        ["FLOWE_RATE_LIMIT_SEARCHES_PER_MINUTE"] = "100000",
        ["FLOWE_RATE_LIMIT_LOG_QUERIES_PER_MINUTE"] = "100000",
        ["FLOWE_MAX_OWNED_PROJECTS_PER_USER"] = "0",
    };

    private int _sequence;

    public string ProjectId { get; private set; } = "";

    /// <summary>The usernames of the case actors, by the role they play.</summary>
    public static string UsernameOf(string actor) => actor switch
    {
        "superAdmin" or "superAdminStale" => SuperAdmin.Username,
        _ => actor.ToLowerInvariant(),
    };

    /// <summary>Builds the project and its people once per app.</summary>
    public async Task EnsureWorldAsync()
    {
        await _worldLock.WaitAsync();
        try
        {
            if (_owner is not null)
            {
                return;
            }

            await EnsureSetUpAsync();
            var owner = await CreateUserAsync("owner");
            foreach (var name in new[] { "admin", "member", "viewer", "outsider", "systemadmin" })
            {
                await CreateUserAsync(name);
            }

            await SetSystemRoleAsync(new TestUser("systemadmin", "", ""), "system_admin");

            var browser = CreateBrowser();
            await browser.SignInAsync(owner);
            var project = await browser.CreateProjectAsync("Matrix", "MAT");
            var projectId = project.GetProperty("id").GetGuid();
            ProjectId = projectId.ToString();
            await AddMemberAsync(projectId, new TestUser("admin", "", ""), ProjectRole.Admin.Id);
            await AddMemberAsync(projectId, new TestUser("member", "", ""), ProjectRole.Member.Id);
            await AddMemberAsync(projectId, new TestUser("viewer", "", ""), ProjectRole.Viewer.Id);

            var board = await browser.ReadBoardAsync("MAT");
            var columns = board.GetProperty("columns").EnumerateArray().Select(column => column.GetProperty("id").GetGuid()).ToArray();
            Columns = (columns[0], columns[1]);
            ProjectKey = "MAT";

            _superAdmin = CreateBrowser();
            await _superAdmin.SignInAsync(SuperAdmin);
            _owner = browser;
        }
        finally
        {
            _worldLock.Release();
        }
    }

    /// <summary>
    /// A new session of the user, written straight into the database, and a client that carries
    /// it like the web app does. Its last re-authentication is now, or an hour ago when stale.
    /// </summary>
    public async Task<HttpClient> CreateSessionClientAsync(string username, bool stale)
    {
        var secrets = Services.GetRequiredService<ISecretGenerator>();
        var token = secrets.CreateToken();
        var csrfToken = secrets.CreateToken();
        await QueryAsAppAsync(async db =>
        {
            var name = Username.Create(username);
            var user = await db.Users.SingleAsync(user => user.Username == name, TestContext.Current.CancellationToken);
            var startedAt = TimeProvider.System.GetUtcNow() - (stale ? TimeSpan.FromHours(1) : TimeSpan.Zero);
            db.Sessions.Add(Session.Start(Guid.CreateVersion7(startedAt), user, secrets.Hash(token), csrfToken, IPAddress.Loopback, "Matrix", startedAt));
            return await db.SaveChangesAsync(TestContext.Current.CancellationToken);
        });

        var client = CreateClient(handleCookies: false);
        client.DefaultRequestHeaders.Add("Origin", "https://flowe.test");
        client.DefaultRequestHeaders.Add("Cookie", $"{SessionCookie}={token}");
        client.DefaultRequestHeaders.Add(Browser.CsrfHeader, csrfToken);
        return client;
    }

    /// <summary>A new user who isn't a member of anything, for a case to invite.</summary>
    public async Task<Guid> NewUserAsync()
    {
        var user = await CreateUserAsync($"case{Interlocked.Increment(ref _sequence)}");
        return await UserIdAsync(user.Username);
    }

    /// <summary>A new Viewer of the case project, for a case to change or remove: every actor with ManageMembers outranks them.</summary>
    public Task<Guid> NewViewerAsync() => NewViewerAsync(Guid.Parse(ProjectId));

    /// <summary>A new Viewer of the given project.</summary>
    public async Task<Guid> NewViewerAsync(Guid projectId)
    {
        var user = await CreateUserAsync($"case{Interlocked.Increment(ref _sequence)}");
        await AddMemberAsync(projectId, user, ProjectRole.Viewer.Id);
        return await UserIdAsync(user.Username);
    }

    /// <summary>A client without a session, as a visitor's browser is.</summary>
    public HttpClient CreateAnonymousClient()
    {
        var client = CreateClient(handleCookies: false);
        client.DefaultRequestHeaders.Add("Origin", "https://flowe.test");
        return client;
    }

    public static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response, HttpStatusCode expected)
    {
        response.StatusCode.ShouldBe(expected, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return await System.Net.Http.Json.HttpContentJsonExtensions.ReadFromJsonAsync<JsonElement>(response.Content, TestContext.Current.CancellationToken);
    }
}
