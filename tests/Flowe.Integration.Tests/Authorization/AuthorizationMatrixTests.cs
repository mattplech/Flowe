// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Accounts.Reauthenticate;
using Flowe.Application.Accounts.SignIn;
using Flowe.Application.Accounts.SignOut;
using Flowe.Application.Boards.GetBoard;
using Flowe.Application.Columns.CreateColumn;
using Flowe.Application.Columns.DeleteColumn;
using Flowe.Application.Columns.MoveColumn;
using Flowe.Application.Columns.UpdateColumn;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Files.GetFile;
using Flowe.Application.Invites.CreateInviteLink;
using Flowe.Application.Invites.ListInvites;
using Flowe.Application.Invites.RevokeInviteLink;
using Flowe.Application.Profile.RemoveAvatar;
using Flowe.Application.Profile.UpdatePreferences;
using Flowe.Application.Profile.UpdateProfile;
using Flowe.Application.Profile.UploadAvatar;
using Flowe.Application.Projects.CheckProjectKey;
using Flowe.Application.Projects.CreateProject;
using Flowe.Application.Projects.ListOwnProjects;
using Flowe.Application.Registration.CheckInviteLink;
using Flowe.Application.Registration.Register;
using Flowe.Application.Setup.CompleteSetup;
using Flowe.Application.Setup.GetSystemStatus;
using Flowe.Application.Tasks.CreateTask;
using Flowe.Application.Tasks.DeleteTask;
using Flowe.Application.Tasks.GetTask;
using Flowe.Application.Tasks.MoveTask;
using Flowe.Application.Tasks.UpdateTask;
using Flowe.Domain.Users;
using Flowe.Integration.Tests.TestHost;
using Flowe.Tests.Authorization;

namespace Flowe.Integration.Tests.Authorization;

/// <summary>
/// Layer 3 of the authorization tests (ADR 0024): for every operation and every kind of actor, the
/// expected answer is computed from the rule tables (layer 1) and the declaration table (layer 2),
/// and the request is sent through REST. One hand-written factory per operation builds a valid
/// request; allowed changes run against objects made for that case. Until tokens arrive with step
/// 7 of the delivery plan, the browser is the only channel.
/// </summary>
public sealed class AuthorizationMatrixTests(AuthorizationMatrixApp app) : IClassFixture<AuthorizationMatrixApp>, IAsyncLifetime
{
    private static readonly ActorCase[] Actors =
    [
        new("anonymous", SignedIn: false, AccessChannel.Browser, SystemRole.User, MemberRole.None, RecentlyReauthenticated: false),
        new("outsider", SignedIn: true, AccessChannel.Browser, SystemRole.User, MemberRole.None, RecentlyReauthenticated: true),
        new("viewer", SignedIn: true, AccessChannel.Browser, SystemRole.User, MemberRole.Viewer, RecentlyReauthenticated: true),
        new("member", SignedIn: true, AccessChannel.Browser, SystemRole.User, MemberRole.Member, RecentlyReauthenticated: true),
        new("admin", SignedIn: true, AccessChannel.Browser, SystemRole.User, MemberRole.Admin, RecentlyReauthenticated: true),
        new("owner", SignedIn: true, AccessChannel.Browser, SystemRole.User, MemberRole.Owner, RecentlyReauthenticated: true),
        new("systemAdmin", SignedIn: true, AccessChannel.Browser, SystemRole.SystemAdmin, MemberRole.None, RecentlyReauthenticated: true),
        new("superAdmin", SignedIn: true, AccessChannel.Browser, SystemRole.SuperAdmin, MemberRole.None, RecentlyReauthenticated: true),
        new("superAdminStale", SignedIn: true, AccessChannel.Browser, SystemRole.SuperAdmin, MemberRole.None, RecentlyReauthenticated: false),
    ];

    private static int _sequence;

    /// <summary>One hand-written factory per operation that an endpoint can call.</summary>
    private static readonly Dictionary<Type, Func<AuthorizationMatrixApp, Task<RequestCase>>> Factories = new()
    {
        [typeof(GetSystemStatus)] = _ => Get("/api/v1/system/status"),
        [typeof(CompleteSetup)] = _ => Send(
            HttpMethod.Post,
            "/api/v1/setup",
            new { setupCode = "AAAA-AAAA-AAAA", username = "setupper", displayName = "Setup", password = "violet pinecone harbor", timeZone = "UTC" },
            allowedStatus: HttpStatusCode.Conflict),
        [typeof(SignIn)] = _ => Send(HttpMethod.Post, "/api/v1/auth/sign-in", new { username = "outsider", password = FloweApp.SuperAdmin.Password }),
        [typeof(Register)] = _ => Send(
            HttpMethod.Post,
            "/api/v1/registration",
            new { username = $"reg{Next()}", displayName = "Registered", password = "violet pinecone harbor", timeZone = "UTC" }),
        [typeof(CheckInviteLink)] = _ => Send(HttpMethod.Post, "/api/v1/registration/invite-check", new { token = "no-such-link" }),
        [typeof(GetCurrentSession)] = _ => Get("/api/v1/session"),
        [typeof(Reauthenticate)] = _ => Send(HttpMethod.Post, "/api/v1/session/reauthenticate", new { password = FloweApp.SuperAdmin.Password }),
        [typeof(SignOut)] = _ => Send(HttpMethod.Delete, "/api/v1/session"),
        [typeof(UpdateProfile)] = _ => Send(HttpMethod.Patch, "/api/v1/me/profile", new { displayName = $"Renamed {Next()}" }),
        [typeof(UpdatePreferences)] = _ => Send(HttpMethod.Patch, "/api/v1/me/preferences", new { timeFormat = "twelveHour" }),
        [typeof(UploadAvatar)] = _ => Task.FromResult(new RequestCase(
            HttpMethod.Put, "/api/v1/me/avatar", null, null, () => Browser.AvatarForm(TestImages.Halves(40, 40), 0, 0, 40))),
        [typeof(RemoveAvatar)] = _ => Send(HttpMethod.Delete, "/api/v1/me/avatar"),
        [typeof(GetFile)] = async app => await Get($"/api/v1/files/{(await app.SuperAdminBrowser.SetAvatarAsync()).FileId}"),
        [typeof(ListOwnProjects)] = _ => Get("/api/v1/projects"),
        [typeof(CreateProject)] = _ => Send(HttpMethod.Post, "/api/v1/projects", new { name = $"Case {Next()}", color = "teal" }),
        [typeof(CheckProjectKey)] = _ => Get("/api/v1/project-keys/availability?name=Anything"),
        [typeof(GetBoard)] = app => Get($"/api/v1/projects/{app.ProjectKey}/board"),
        [typeof(CreateColumn)] = app => Send(HttpMethod.Post, $"/api/v1/projects/{app.ProjectKey}/columns"),
        [typeof(UpdateColumn)] = async app =>
            await Send(HttpMethod.Patch, $"/api/v1/projects/{app.ProjectKey}/columns/{await NewColumnAsync(app)}", new { name = $"Renamed {Next()}" }),
        [typeof(MoveColumn)] = async app =>
            await Send(HttpMethod.Post, $"/api/v1/projects/{app.ProjectKey}/columns/{await NewColumnAsync(app)}/move", new { after = app.Columns.First }),
        [typeof(DeleteColumn)] = async app => await Send(HttpMethod.Delete, $"/api/v1/projects/{app.ProjectKey}/columns/{await NewColumnAsync(app)}"),
        [typeof(GetTask)] = async app => await Get($"/api/v1/tasks/{await NewTaskAsync(app)}"),
        [typeof(CreateTask)] = app => Send(HttpMethod.Post, $"/api/v1/projects/{app.ProjectKey}/tasks", new { columnId = app.Columns.First, title = "Created" }),
        [typeof(UpdateTask)] = async app => await Send(HttpMethod.Patch, $"/api/v1/tasks/{await NewTaskAsync(app)}", new { title = "Changed" }),
        [typeof(MoveTask)] = async app => await Send(HttpMethod.Post, $"/api/v1/tasks/{await NewTaskAsync(app)}/move", new { columnId = app.Columns.Second }),
        [typeof(DeleteTask)] = async app => await Send(HttpMethod.Delete, $"/api/v1/tasks/{await NewTaskAsync(app)}"),
        [typeof(ListInvites)] = _ => Get("/api/v1/admin/invites"),
        [typeof(CreateInviteLink)] = _ => Send(HttpMethod.Post, "/api/v1/admin/invites", new { expiresInDays = 7 }),
        [typeof(RevokeInviteLink)] = async app =>
        {
            var (id, _) = await app.SuperAdminBrowser.CreateInviteLinkAsync();
            return await Send(HttpMethod.Delete, $"/api/v1/admin/invites/{id}");
        },
    };

    public static TheoryData<string, string> Cases { get; } =
    [
        .. from operation in OperationDeclarations.All
           where operation.Kind != AuthorizationKind.Internal
           from actor in Actors
           select new TheoryDataRow<string, string>(operation.Request.Name, actor.Name),
    ];

    public async ValueTask InitializeAsync() => await app.EnsureWorldAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public void Every_operation_an_endpoint_can_call_has_a_request_factory() =>
        OperationDeclarations.All.Where(operation => operation.Kind != AuthorizationKind.Internal)
            .Select(operation => operation.Request.Name).Order()
            .ShouldBe(Factories.Keys.Select(request => request.Name).Order());

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Each_operation_answers_each_actor_as_the_rules_say(string operationName, string actorName)
    {
        var operation = OperationDeclarations.All.Single(row => row.Request.Name == operationName);
        var actor = Actors.Single(actor => actor.Name == actorName);
        var expected = AuthorizationRuleTables.ExpectedRefusal(operation, actor);
        var request = await Factories[operation.Request](app);

        using var client = actor.SignedIn
            ? await app.CreateSessionClientAsync(AuthorizationMatrixApp.UsernameOf(actor.Name), stale: !actor.RecentlyReauthenticated)
            : app.CreateAnonymousClient();
        using var message = new HttpRequestMessage(request.Method, request.Path)
        {
            Content = request.Content?.Invoke() ?? (request.Body is null ? null : JsonContent.Create(request.Body)),
        };
        using var response = await client.SendAsync(message, TestContext.Current.CancellationToken);

        if (expected is null)
        {
            var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
            if (request.AllowedStatus is { } allowedStatus)
            {
                response.StatusCode.ShouldBe(allowedStatus, body);
            }
            else
            {
                response.IsSuccessStatusCode.ShouldBeTrue($"{(int)response.StatusCode}: {body}");
            }
        }
        else
        {
            (await response.ReadErrorCodeAsync()).ShouldBe(expected);
        }
    }

    private static int Next() => Interlocked.Increment(ref _sequence);

    private static Task<RequestCase> Get(string path) => Task.FromResult(new RequestCase(HttpMethod.Get, path, null, null));

    private static Task<RequestCase> Send(HttpMethod method, string path, object? body = null, HttpStatusCode? allowedStatus = null) =>
        Task.FromResult(new RequestCase(method, path, body, allowedStatus));

    private static async Task<Guid> NewColumnAsync(AuthorizationMatrixApp app) =>
        (await app.Owner.AddColumnAsync(app.ProjectKey)).GetProperty("id").GetGuid();

    private static async Task<string> NewTaskAsync(AuthorizationMatrixApp app) =>
        (await app.Owner.CreateTaskAsync(app.ProjectKey, app.Columns.First, $"Task {Next()}")).GetProperty("key").GetString()!;

    /// <summary>
    /// A request to send. <c>AllowedStatus</c> is the answer when the rules allow it, if that isn't
    /// a success: setup, for one, is long completed. <c>Content</c> makes a body that isn't JSON, such as a form.
    /// </summary>
    private sealed record RequestCase(HttpMethod Method, string Path, object? Body, HttpStatusCode? AllowedStatus, Func<HttpContent>? Content = null);
}
