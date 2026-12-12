// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Accounts.Reauthenticate;
using Flowe.Application.Accounts.SignIn;
using Flowe.Application.Accounts.SignOut;
using Flowe.Application.Boards.GetBoard;
using Flowe.Application.Columns.CreateColumn;
using Flowe.Application.Columns.DeleteColumn;
using Flowe.Application.Columns.MoveColumn;
using Flowe.Application.Columns.RestoreColumn;
using Flowe.Application.Columns.SetSortMode;
using Flowe.Application.Columns.UpdateColumn;
using Flowe.Application.Common.Actors;
using Flowe.Application.Common.Authorization;
using Flowe.Application.Files.GetFile;
using Flowe.Application.Invites.CreateInviteLink;
using Flowe.Application.Invites.ListInvites;
using Flowe.Application.Invites.RevokeInviteLink;
using Flowe.Application.Logs.GetTaskHistory;
using Flowe.Application.Logs.ListActivity;
using Flowe.Application.Members.AcceptInvitation;
using Flowe.Application.Members.ChangeInvitationRole;
using Flowe.Application.Members.ChangeMemberRole;
using Flowe.Application.Members.DeclineInvitation;
using Flowe.Application.Members.InviteMember;
using Flowe.Application.Members.LeaveProject;
using Flowe.Application.Members.ListMembers;
using Flowe.Application.Members.ListOwnInvitations;
using Flowe.Application.Members.ListProjectInvitations;
using Flowe.Application.Members.RemoveMember;
using Flowe.Application.Members.RevokeInvitation;
using Flowe.Application.Members.SearchInvitees;
using Flowe.Application.Profile.RemoveAvatar;
using Flowe.Application.Profile.UpdatePreferences;
using Flowe.Application.Profile.UpdateProfile;
using Flowe.Application.Profile.UploadAvatar;
using Flowe.Application.Projects.CheckProjectKey;
using Flowe.Application.Projects.CreateProject;
using Flowe.Application.Projects.CreateProjectTag;
using Flowe.Application.Projects.DeleteProject;
using Flowe.Application.Projects.DeleteProjectTag;
using Flowe.Application.Projects.GetProject;
using Flowe.Application.Projects.ListOwnProjects;
using Flowe.Application.Projects.RecordProjectOpened;
using Flowe.Application.Projects.SetFavorite;
using Flowe.Application.Projects.TransferOwnership;
using Flowe.Application.Projects.UpdateProject;
using Flowe.Application.Projects.UpdateProjectTag;
using Flowe.Application.Registration.CheckInviteLink;
using Flowe.Application.Registration.Register;
using Flowe.Application.Setup.CompleteSetup;
using Flowe.Application.Setup.GetSystemStatus;
using Flowe.Application.Tags.CreateTag;
using Flowe.Application.Tags.DeleteTag;
using Flowe.Application.Tags.ListTags;
using Flowe.Application.Tags.RestoreTag;
using Flowe.Application.Tags.UpdateTag;
using Flowe.Application.Tasks.AddTaskAssignee;
using Flowe.Application.Tasks.AddTaskTag;
using Flowe.Application.Tasks.CreateTask;
using Flowe.Application.Tasks.DeleteTask;
using Flowe.Application.Tasks.GetTask;
using Flowe.Application.Tasks.MoveTask;
using Flowe.Application.Tasks.RemoveTaskAssignee;
using Flowe.Application.Tasks.RemoveTaskTag;
using Flowe.Application.Tasks.RestoreTask;
using Flowe.Application.Tasks.UpdateTask;
using Flowe.Application.Trash.EmptyTrash;
using Flowe.Application.Trash.GetTrash;
using Flowe.Application.Trash.PurgeColumn;
using Flowe.Application.Trash.PurgeTag;
using Flowe.Application.Trash.PurgeTask;
using Flowe.Domain.Projects;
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
        [typeof(GetProject)] = app => Get($"/api/v1/projects/{app.ProjectKey}"),
        [typeof(UpdateProject)] = app => Send(HttpMethod.Patch, $"/api/v1/projects/{app.ProjectKey}", new { color = "teal" }),
        [typeof(GetBoard)] = app => Get($"/api/v1/projects/{app.ProjectKey}/board"),
        [typeof(SetFavorite)] = app => Send(HttpMethod.Put, $"/api/v1/projects/{app.ProjectKey}/favorite"),
        [typeof(RecordProjectOpened)] = app => Send(HttpMethod.Post, $"/api/v1/projects/{app.ProjectKey}/opened"),
        [typeof(SetSortMode)] = app =>
            Send(HttpMethod.Put, $"/api/v1/projects/{app.ProjectKey}/columns/{app.Columns.First}/sort-mode", new { mode = "dueDate" }),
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
        [typeof(AddTaskAssignee)] = async app =>
            await Send(HttpMethod.Put, $"/api/v1/tasks/{await NewTaskAsync(app)}/assignees/{await app.UserIdAsync("member")}"),
        [typeof(RemoveTaskAssignee)] = async app =>
        {
            var task = await NewTaskAsync(app);
            var memberId = await app.UserIdAsync("member");
            (await app.Owner.AddAssigneeAsync(task, memberId)).EnsureSuccessStatusCode();
            return await Send(HttpMethod.Delete, $"/api/v1/tasks/{task}/assignees/{memberId}");
        },
        [typeof(ListTags)] = app => Get($"/api/v1/projects/{app.ProjectKey}/tags"),
        [typeof(CreateTag)] = app => Send(HttpMethod.Post, $"/api/v1/projects/{app.ProjectKey}/tags", new { name = $"Tag {Next()}", color = "rose" }),
        [typeof(UpdateTag)] = async app =>
            await Send(HttpMethod.Patch, $"/api/v1/projects/{app.ProjectKey}/tags/{await NewTagAsync(app)}", new { name = $"Renamed {Next()}" }),
        [typeof(DeleteTag)] = async app => await Send(HttpMethod.Delete, $"/api/v1/projects/{app.ProjectKey}/tags/{await NewTagAsync(app)}"),
        [typeof(AddTaskTag)] = async app => await Send(HttpMethod.Put, $"/api/v1/tasks/{await NewTaskAsync(app)}/tags/{await NewTagAsync(app)}"),
        [typeof(RemoveTaskTag)] = async app =>
        {
            var task = await NewTaskAsync(app);
            var tag = await NewTagAsync(app);
            (await app.Owner.AddTaskTagAsync(task, tag)).EnsureSuccessStatusCode();
            return await Send(HttpMethod.Delete, $"/api/v1/tasks/{task}/tags/{tag}");
        },
        [typeof(CreateProjectTag)] = app =>
            Send(HttpMethod.Post, $"/api/v1/projects/{app.ProjectKey}/project-tags", new { name = $"Label {Next()}", color = "amber" }),
        [typeof(UpdateProjectTag)] = async app =>
            await Send(HttpMethod.Patch, $"/api/v1/projects/{app.ProjectKey}/project-tags/{await NewProjectTagAsync(app)}", new { color = "violet" }),
        [typeof(DeleteProjectTag)] = async app =>
            await Send(HttpMethod.Delete, $"/api/v1/projects/{app.ProjectKey}/project-tags/{await NewProjectTagAsync(app)}"),
        [typeof(ListMembers)] = app => Get($"/api/v1/projects/{app.ProjectKey}/members"),
        [typeof(ListProjectInvitations)] = app => Get($"/api/v1/projects/{app.ProjectKey}/invitations"),
        [typeof(ListOwnInvitations)] = _ => Get("/api/v1/me/invitations"),
        [typeof(ListActivity)] = app => Get($"/api/v1/projects/{app.ProjectKey}/activity?group=tasks"),
        [typeof(GetTaskHistory)] = async app => await Get($"/api/v1/tasks/{await NewTaskAsync(app)}/history"),
        [typeof(GetTrash)] = app => Get($"/api/v1/projects/{app.ProjectKey}/trash"),
        [typeof(RestoreTask)] = async app => await Send(HttpMethod.Post, $"/api/v1/tasks/{await TrashedTaskAsync(app)}/restore"),
        [typeof(RestoreColumn)] = async app =>
            await Send(HttpMethod.Post, $"/api/v1/projects/{app.ProjectKey}/columns/{await TrashedColumnAsync(app)}/restore"),
        [typeof(RestoreTag)] = async app => await Send(HttpMethod.Post, $"/api/v1/projects/{app.ProjectKey}/tags/{await TrashedTagAsync(app)}/restore"),
        [typeof(PurgeTask)] = async app => await Send(HttpMethod.Delete, $"/api/v1/tasks/{await TrashedTaskAsync(app)}/trash"),
        [typeof(PurgeColumn)] = async app =>
            await Send(HttpMethod.Delete, $"/api/v1/projects/{app.ProjectKey}/columns/{await TrashedColumnAsync(app)}/trash"),
        [typeof(PurgeTag)] = async app => await Send(HttpMethod.Delete, $"/api/v1/projects/{app.ProjectKey}/tags/{await TrashedTagAsync(app)}/trash"),
        [typeof(EmptyTrash)] = async app =>
        {
            await TrashedTaskAsync(app);
            return await Send(HttpMethod.Delete, $"/api/v1/projects/{app.ProjectKey}/trash");
        },
        [typeof(SearchInvitees)] = app => Get($"/api/v1/projects/{app.ProjectKey}/invitees?text=case"),
        [typeof(InviteMember)] = async app =>
            await Send(HttpMethod.Post, $"/api/v1/projects/{app.ProjectKey}/invitations", new { userId = await app.NewUserAsync() }),
        [typeof(ChangeInvitationRole)] = async app =>
            await Send(HttpMethod.Patch, $"/api/v1/projects/{app.ProjectKey}/invitations/{await NewInvitationAsync(app)}", new { role = "member" }),
        [typeof(RevokeInvitation)] = async app =>
            await Send(HttpMethod.Delete, $"/api/v1/projects/{app.ProjectKey}/invitations/{await NewInvitationAsync(app)}"),
        [typeof(ChangeMemberRole)] = async app =>
            await Send(HttpMethod.Patch, $"/api/v1/projects/{app.ProjectKey}/members/{await app.NewViewerAsync()}", new { role = "member" }),
        [typeof(RemoveMember)] = async app =>
            await Send(HttpMethod.Delete, $"/api/v1/projects/{app.ProjectKey}/members/{await app.NewViewerAsync()}"),
    };

    /// <summary>
    /// Factories for operations about the actor themselves, answering their own invitation and
    /// leaving, and for those that would end the case project: transferring its ownership and
    /// deleting it. Each builds its own project, so no case changes the project the others run in.
    /// </summary>
    private static readonly Dictionary<Type, Func<AuthorizationMatrixApp, ActorCase, Task<RequestCase>>> ActorFactories = new()
    {
        [typeof(AcceptInvitation)] = async (app, actor) =>
            await Send(HttpMethod.Post, $"/api/v1/me/invitations/{await InvitationOfAsync(app, actor)}/accept"),
        [typeof(DeclineInvitation)] = async (app, actor) =>
            await Send(HttpMethod.Post, $"/api/v1/me/invitations/{await InvitationOfAsync(app, actor)}/decline"),
        [typeof(LeaveProject)] = async (app, actor) =>
        {
            // The Owner may call it, but the Owner can't leave (requirements §7.4).
            var (key, _) = await ProjectOfAsync(app, actor);
            return await Send(
                HttpMethod.Post,
                $"/api/v1/projects/{key}/leave",
                allowedStatus: actor.ProjectRole == MemberRole.Owner ? HttpStatusCode.Conflict : null);
        },
        [typeof(TransferOwnership)] = async (app, actor) =>
        {
            var (key, projectId) = await ProjectOfAsync(app, actor);
            return await Send(HttpMethod.Post, $"/api/v1/projects/{key}/ownership", new { userId = await app.NewViewerAsync(projectId) });
        },
        [typeof(DeleteProject)] = async (app, actor) =>
            await Send(HttpMethod.Delete, $"/api/v1/projects/{(await ProjectOfAsync(app, actor)).Key}"),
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
            .ShouldBe(Factories.Keys.Concat(ActorFactories.Keys).Select(request => request.Name).Order());

    [Theory]
    [MemberData(nameof(Cases))]
    public async Task Each_operation_answers_each_actor_as_the_rules_say(string operationName, string actorName)
    {
        var operation = OperationDeclarations.All.Single(row => row.Request.Name == operationName);
        var actor = Actors.Single(actor => actor.Name == actorName);
        var expected = AuthorizationRuleTables.ExpectedRefusal(operation, actor);
        var request = Factories.TryGetValue(operation.Request, out var factory)
            ? await factory(app)
            : await ActorFactories[operation.Request](app, actor);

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

    private static Task<Guid> NewTagAsync(AuthorizationMatrixApp app) => app.Owner.CreateTagAsync(app.ProjectKey, $"Case tag {Next()}");

    /// <summary>
    /// A project tag of the case project. Each case adds one, and the project allows 20, so the
    /// case deletes the oldest ones beyond a few.
    /// </summary>
    private static async Task<Guid> NewProjectTagAsync(AuthorizationMatrixApp app)
    {
        using (var project = await app.Owner.GetProjectAsync(app.ProjectKey))
        {
            var tags = (await project.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("tags");
            foreach (var old in tags.EnumerateArray().Take(Math.Max(0, tags.GetArrayLength() - 5)))
            {
                (await app.Owner.DeleteProjectTagAsync(app.ProjectKey, old.GetProperty("id").GetGuid())).EnsureSuccessStatusCode();
            }
        }

        return await app.Owner.CreateProjectTagAsync(app.ProjectKey, $"Case label {Next()}");
    }

    private static async Task<Guid> NewColumnAsync(AuthorizationMatrixApp app) =>
        (await app.Owner.AddColumnAsync(app.ProjectKey)).GetProperty("id").GetGuid();

    /// <summary>A pending Viewer invitation to the case project, which every actor with ManageMembers outranks.</summary>
    private static async Task<Guid> NewInvitationAsync(AuthorizationMatrixApp app) =>
        await app.Owner.InviteAsync(app.ProjectKey, await app.NewUserAsync());

    /// <summary>
    /// An invitation for the actor to a new project, sent by its Owner, or none for an anonymous
    /// actor. The case project's Owner can't invite themselves, so the Super Admin invites them.
    /// </summary>
    private static async Task<Guid> InvitationOfAsync(AuthorizationMatrixApp app, ActorCase actor)
    {
        if (!actor.SignedIn)
        {
            return Guid.NewGuid();
        }

        var inviter = actor.ProjectRole == MemberRole.Owner ? app.SuperAdminBrowser : app.Owner;
        var key = (await inviter.CreateProjectAsync($"Invitation {Next()}")).GetProperty("key").GetString()!;
        return await inviter.InviteAsync(key, await app.UserIdAsync(AuthorizationMatrixApp.UsernameOf(actor.Name)));
    }

    /// <summary>
    /// A new project, built like the case project, in which the actor plays their role: the case
    /// project's Owner owns it, and other members are added with their role.
    /// </summary>
    private static async Task<(string Key, Guid Id)> ProjectOfAsync(AuthorizationMatrixApp app, ActorCase actor)
    {
        var project = await app.Owner.CreateProjectAsync($"Own {Next()}");
        var key = project.GetProperty("key").GetString()!;
        var projectId = project.GetProperty("id").GetGuid();
        if (actor.ProjectRole is not (MemberRole.None or MemberRole.Owner))
        {
            await app.AddMemberAsync(projectId, new TestUser(AuthorizationMatrixApp.UsernameOf(actor.Name), "", ""), RoleIdOf(actor.ProjectRole));
        }

        return (key, projectId);
    }

    private static Guid RoleIdOf(MemberRole role) => role switch
    {
        MemberRole.Admin => ProjectRole.Admin.Id,
        MemberRole.Member => ProjectRole.Member.Id,
        MemberRole.Viewer => ProjectRole.Viewer.Id,
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Only roles below Owner are added."),
    };

    private static async Task<string> NewTaskAsync(AuthorizationMatrixApp app) =>
        (await app.Owner.CreateTaskAsync(app.ProjectKey, app.Columns.First, $"Task {Next()}")).GetProperty("key").GetString()!;

    /// <summary>A task of the case project in the trash, whose column is on the board.</summary>
    private static async Task<string> TrashedTaskAsync(AuthorizationMatrixApp app)
    {
        var task = await NewTaskAsync(app);
        (await app.Owner.DeleteTaskAsync(task)).EnsureSuccessStatusCode();
        return task;
    }

    private static async Task<Guid> TrashedColumnAsync(AuthorizationMatrixApp app)
    {
        var column = await NewColumnAsync(app);
        (await app.Owner.DeleteColumnAsync(app.ProjectKey, column)).EnsureSuccessStatusCode();
        return column;
    }

    private static async Task<Guid> TrashedTagAsync(AuthorizationMatrixApp app)
    {
        var tag = await NewTagAsync(app);
        (await app.Owner.DeleteTagAsync(app.ProjectKey, tag)).EnsureSuccessStatusCode();
        return tag;
    }

    /// <summary>
    /// A request to send. <c>AllowedStatus</c> is the answer when the rules allow it, if that isn't
    /// a success: setup, for one, is long completed. <c>Content</c> makes a body that isn't JSON, such as a form.
    /// </summary>
    private sealed record RequestCase(HttpMethod Method, string Path, object? Body, HttpStatusCode? AllowedStatus, Func<HttpContent>? Content = null);
}
