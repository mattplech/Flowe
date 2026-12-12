// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net.Http.Json;
using System.Text.Json;

namespace Flowe.Integration.Tests.TestHost;

/// <summary>
/// Talks to the API the way the web app does: from its own origin, with the session cookie, and
/// with the session's CSRF token once signed in.
/// </summary>
public sealed class Browser : IDisposable
{
    public const string CsrfHeader = "X-CSRF-Token";

    /// <param name="http">The client, which talks to the app.</param>
    /// <param name="origin">The web app's origin: the public URL's, unless the app has another one.</param>
    public Browser(HttpClient http, string origin = "https://flowe.test")
    {
        Http = http;
        Http.DefaultRequestHeaders.Add("Origin", origin);
    }

    public HttpClient Http { get; }

    public Task<HttpResponseMessage> CompleteSetupAsync(string setupCode, TestUser user) =>
        Http.PostAsJsonAsync(
            "/api/v1/setup",
            new { setupCode, user.Username, user.DisplayName, user.Password, timeZone = "Europe/Prague" },
            TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> TrySignInAsync(string username, string password) =>
        Http.PostAsJsonAsync("/api/v1/auth/sign-in", new { username, password }, TestContext.Current.CancellationToken);

    /// <summary>Signs in and keeps the CSRF token for later requests, as the web app does.</summary>
    /// <returns>The session cookie, as a <c>Cookie</c> header would carry it.</returns>
    public async Task<string> SignInAsync(TestUser user)
    {
        using var response = await TrySignInAsync(user.Username, user.Password);
        response.EnsureSuccessStatusCode();
        var session = await GetSessionAsync();
        Http.DefaultRequestHeaders.Remove(CsrfHeader);
        Http.DefaultRequestHeaders.Add(CsrfHeader, session.GetProperty("csrfToken").GetString());
        return response.Headers.GetValues("Set-Cookie").Single().Split(';')[0];
    }

    public Task<HttpResponseMessage> TryCreateProjectAsync(string name, string? key = null, string color = "teal", string? description = null) =>
        Http.PostAsJsonAsync("/api/v1/projects", new { name, key, description, color }, TestContext.Current.CancellationToken);

    /// <summary>Creates a project and returns it as the API describes it.</summary>
    public async Task<JsonElement> CreateProjectAsync(string name, string? key = null, string color = "teal")
    {
        using var response = await TryCreateProjectAsync(name, key, color);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> GetBoardAsync(string project) =>
        Http.GetAsync($"/api/v1/projects/{project}/board", TestContext.Current.CancellationToken);

    /// <summary>A board the user can open, as the API describes it.</summary>
    public async Task<JsonElement> ReadBoardAsync(string project)
    {
        using var response = await GetBoardAsync(project);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> TryAddColumnAsync(string project) =>
        Http.PostAsync($"/api/v1/projects/{project}/columns", content: null, TestContext.Current.CancellationToken);

    /// <summary>"Add column", returning the new column.</summary>
    public async Task<JsonElement> AddColumnAsync(string project)
    {
        using var response = await TryAddColumnAsync(project);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> UpdateColumnAsync(string project, Guid columnId, object changes) =>
        Http.PatchAsJsonAsync($"/api/v1/projects/{project}/columns/{columnId}", changes, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> MoveColumnAsync(string project, Guid columnId, Guid? after = null, Guid? before = null) =>
        Http.PostAsJsonAsync($"/api/v1/projects/{project}/columns/{columnId}/move", new { after, before }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> DeleteColumnAsync(string project, Guid columnId) =>
        Http.DeleteAsync($"/api/v1/projects/{project}/columns/{columnId}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> TryCreateTaskAsync(string project, object task) =>
        Http.PostAsJsonAsync($"/api/v1/projects/{project}/tasks", task, TestContext.Current.CancellationToken);

    /// <summary>Creates a task with a title in a column, returning it as the API describes it.</summary>
    public async Task<JsonElement> CreateTaskAsync(string project, Guid columnId, string title)
    {
        using var response = await TryCreateTaskAsync(project, new { columnId, title });
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    public Task<HttpResponseMessage> GetTaskAsync(string task) =>
        Http.GetAsync($"/api/v1/tasks/{task}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> UpdateTaskAsync(string task, object changes) =>
        Http.PatchAsJsonAsync($"/api/v1/tasks/{task}", changes, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> MoveTaskAsync(string task, Guid columnId, Guid? after = null, Guid? before = null) =>
        Http.PostAsJsonAsync($"/api/v1/tasks/{task}/move", new { columnId, after, before }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> DeleteTaskAsync(string task) =>
        Http.DeleteAsync($"/api/v1/tasks/{task}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> ReauthenticateAsync(string password) =>
        Http.PostAsJsonAsync("/api/v1/session/reauthenticate", new { password }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> TryCreateInviteLinkAsync(int expiresInDays = 7) =>
        Http.PostAsJsonAsync("/api/v1/admin/invites", new { expiresInDays }, TestContext.Current.CancellationToken);

    /// <summary>Creates an invite link and returns the token from its URL, as the person invited would get it.</summary>
    public async Task<(Guid Id, string Token)> CreateInviteLinkAsync(int expiresInDays = 7)
    {
        using var response = await TryCreateInviteLinkAsync(expiresInDays);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created);
        var link = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        var url = link.GetProperty("url").GetString()!;
        return (link.GetProperty("id").GetGuid(), url[(url.IndexOf("#invite=", StringComparison.Ordinal) + "#invite=".Length)..]);
    }

    public Task<HttpResponseMessage> ListInvitesAsync() =>
        Http.GetAsync("/api/v1/admin/invites", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RevokeInviteLinkAsync(Guid id) =>
        Http.DeleteAsync($"/api/v1/admin/invites/{id}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> CheckInviteLinkAsync(string token) =>
        Http.PostAsJsonAsync("/api/v1/registration/invite-check", new { token }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RegisterAsync(TestUser user, string? inviteToken) =>
        Http.PostAsJsonAsync(
            "/api/v1/registration",
            new { user.Username, user.DisplayName, user.Password, timeZone = "Europe/Berlin", inviteToken },
            TestContext.Current.CancellationToken);

    public async Task<JsonElement> GetSessionAsync() =>
        await Http.GetFromJsonAsync<JsonElement>("/api/v1/session", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> UpdateProfileAsync(string displayName) =>
        Http.PatchAsJsonAsync("/api/v1/me/profile", new { displayName }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> UpdatePreferencesAsync(object changes) =>
        Http.PatchAsJsonAsync("/api/v1/me/preferences", changes, TestContext.Current.CancellationToken);

    /// <summary>The avatar upload's form: the image as <c>file</c> and the square as <c>cropX</c>, <c>cropY</c> and <c>cropSize</c>.</summary>
    public static MultipartFormDataContent AvatarForm(byte[] image, int cropX, int cropY, int cropSize, string fileName = "avatar.png")
    {
        var form = new MultipartFormDataContent
        {
            { new ByteArrayContent(image), "file", fileName },
            { new StringContent(cropX.ToString(System.Globalization.CultureInfo.InvariantCulture)), "cropX" },
            { new StringContent(cropY.ToString(System.Globalization.CultureInfo.InvariantCulture)), "cropY" },
            { new StringContent(cropSize.ToString(System.Globalization.CultureInfo.InvariantCulture)), "cropSize" },
        };
        return form;
    }

    public async Task<HttpResponseMessage> UploadAvatarAsync(byte[] image, int cropX, int cropY, int cropSize, string fileName = "avatar.png")
    {
        using var form = AvatarForm(image, cropX, cropY, cropSize, fileName);
        return await Http.PutAsync("/api/v1/me/avatar", form, TestContext.Current.CancellationToken);
    }

    /// <summary>Uploads a 100 by 100 picture as the avatar and returns its files' IDs.</summary>
    public async Task<(Guid FileId, Guid ThumbnailFileId)> SetAvatarAsync()
    {
        using var response = await UploadAvatarAsync(TestImages.Halves(100, 100), 0, 0, 100);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.OK, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        var avatar = (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("avatar");
        return (avatar.GetProperty("fileId").GetGuid(), avatar.GetProperty("thumbnailFileId").GetGuid());
    }

    public Task<HttpResponseMessage> RemoveAvatarAsync() =>
        Http.DeleteAsync("/api/v1/me/avatar", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> GetFileAsync(Guid id) =>
        Http.GetAsync($"/api/v1/files/{id}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> ListMembersAsync(string project) =>
        Http.GetAsync($"/api/v1/projects/{project}/members", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> ListProjectInvitationsAsync(string project) =>
        Http.GetAsync($"/api/v1/projects/{project}/invitations", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> SearchInviteesAsync(string project, string text) =>
        Http.GetAsync($"/api/v1/projects/{project}/invitees?text={Uri.EscapeDataString(text)}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> TryInviteAsync(string project, Guid userId, string? role = null) =>
        Http.PostAsJsonAsync($"/api/v1/projects/{project}/invitations", new { userId, role }, TestContext.Current.CancellationToken);

    /// <summary>Invites a user and returns the invitation's ID.</summary>
    public async Task<Guid> InviteAsync(string project, Guid userId, string? role = null)
    {
        using var response = await TryInviteAsync(project, userId, role);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("id").GetGuid();
    }

    public Task<HttpResponseMessage> ChangeInvitationRoleAsync(string project, Guid invitationId, string role) =>
        Http.PatchAsJsonAsync($"/api/v1/projects/{project}/invitations/{invitationId}", new { role }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RevokeInvitationAsync(string project, Guid invitationId) =>
        Http.DeleteAsync($"/api/v1/projects/{project}/invitations/{invitationId}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> ChangeMemberRoleAsync(string project, Guid userId, string role) =>
        Http.PatchAsJsonAsync($"/api/v1/projects/{project}/members/{userId}", new { role }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RemoveMemberAsync(string project, Guid userId) =>
        Http.DeleteAsync($"/api/v1/projects/{project}/members/{userId}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> LeaveProjectAsync(string project) =>
        Http.PostAsync($"/api/v1/projects/{project}/leave", null, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> ListOwnInvitationsAsync() =>
        Http.GetAsync("/api/v1/me/invitations", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> AcceptInvitationAsync(Guid invitationId) =>
        Http.PostAsync($"/api/v1/me/invitations/{invitationId}/accept", null, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> DeclineInvitationAsync(Guid invitationId) =>
        Http.PostAsync($"/api/v1/me/invitations/{invitationId}/decline", null, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> AddAssigneeAsync(string task, Guid userId) =>
        Http.PutAsync($"/api/v1/tasks/{task}/assignees/{userId}", null, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RemoveAssigneeAsync(string task, Guid userId) =>
        Http.DeleteAsync($"/api/v1/tasks/{task}/assignees/{userId}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> ListActivityAsync(string project, string query = "") =>
        Http.GetAsync($"/api/v1/projects/{project}/activity{query}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> GetTaskHistoryAsync(string task, string query = "") =>
        Http.GetAsync($"/api/v1/tasks/{task}/history{query}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> GetProjectAsync(string project) =>
        Http.GetAsync($"/api/v1/projects/{project}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> UpdateProjectAsync(string project, object changes) =>
        Http.PatchAsJsonAsync($"/api/v1/projects/{project}", changes, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> TransferOwnershipAsync(string project, Guid userId) =>
        Http.PostAsJsonAsync($"/api/v1/projects/{project}/ownership", new { userId }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> DeleteProjectAsync(string project) =>
        Http.DeleteAsync($"/api/v1/projects/{project}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> AddFavoriteAsync(string project) =>
        Http.PutAsync($"/api/v1/projects/{project}/favorite", null, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RemoveFavoriteAsync(string project) =>
        Http.DeleteAsync($"/api/v1/projects/{project}/favorite", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RecordProjectOpenedAsync(string project) =>
        Http.PostAsync($"/api/v1/projects/{project}/opened", null, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> SetSortModeAsync(string project, Guid columnId, string mode) =>
        Http.PutAsJsonAsync($"/api/v1/projects/{project}/columns/{columnId}/sort-mode", new { mode }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> ListTagsAsync(string project) =>
        Http.GetAsync($"/api/v1/projects/{project}/tags", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> TryCreateTagAsync(string project, string name, string color = "blue") =>
        Http.PostAsJsonAsync($"/api/v1/projects/{project}/tags", new { name, color }, TestContext.Current.CancellationToken);

    /// <summary>Creates a tag of the project's tasks and returns its ID.</summary>
    public async Task<Guid> CreateTagAsync(string project, string name, string color = "blue")
    {
        using var response = await TryCreateTagAsync(project, name, color);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("id").GetGuid();
    }

    public Task<HttpResponseMessage> UpdateTagAsync(string project, Guid tagId, object changes) =>
        Http.PatchAsJsonAsync($"/api/v1/projects/{project}/tags/{tagId}", changes, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> DeleteTagAsync(string project, Guid tagId) =>
        Http.DeleteAsync($"/api/v1/projects/{project}/tags/{tagId}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> GetTrashAsync(string project) =>
        Http.GetAsync($"/api/v1/projects/{project}/trash", TestContext.Current.CancellationToken);

    /// <summary>Restores a task to its own column, or to another column on the board.</summary>
    public Task<HttpResponseMessage> RestoreTaskAsync(string task, Guid? columnId = null) =>
        Http.PostAsJsonAsync($"/api/v1/tasks/{task}/restore", new { columnId }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RestoreColumnAsync(string project, Guid columnId) =>
        Http.PostAsync($"/api/v1/projects/{project}/columns/{columnId}/restore", null, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RestoreTagAsync(string project, Guid tagId) =>
        Http.PostAsync($"/api/v1/projects/{project}/tags/{tagId}/restore", null, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> PurgeTaskAsync(string task) =>
        Http.DeleteAsync($"/api/v1/tasks/{task}/trash", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> PurgeColumnAsync(string project, Guid columnId) =>
        Http.DeleteAsync($"/api/v1/projects/{project}/columns/{columnId}/trash", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> PurgeTagAsync(string project, Guid tagId) =>
        Http.DeleteAsync($"/api/v1/projects/{project}/tags/{tagId}/trash", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> EmptyTrashAsync(string project) =>
        Http.DeleteAsync($"/api/v1/projects/{project}/trash", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> AddTaskTagAsync(string task, Guid tagId) =>
        Http.PutAsync($"/api/v1/tasks/{task}/tags/{tagId}", null, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> RemoveTaskTagAsync(string task, Guid tagId) =>
        Http.DeleteAsync($"/api/v1/tasks/{task}/tags/{tagId}", TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> TryCreateProjectWithTagsAsync(string name, object[] tags) =>
        Http.PostAsJsonAsync("/api/v1/projects", new { name, color = "teal", tags }, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> TryCreateProjectTagAsync(string project, string name, string color = "blue") =>
        Http.PostAsJsonAsync($"/api/v1/projects/{project}/project-tags", new { name, color }, TestContext.Current.CancellationToken);

    /// <summary>Creates a project tag and returns its ID.</summary>
    public async Task<Guid> CreateProjectTagAsync(string project, string name, string color = "blue")
    {
        using var response = await TryCreateProjectTagAsync(project, name, color);
        response.StatusCode.ShouldBe(System.Net.HttpStatusCode.Created, await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken));
        return (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("id").GetGuid();
    }

    public Task<HttpResponseMessage> UpdateProjectTagAsync(string project, Guid tagId, object changes) =>
        Http.PatchAsJsonAsync($"/api/v1/projects/{project}/project-tags/{tagId}", changes, TestContext.Current.CancellationToken);

    public Task<HttpResponseMessage> DeleteProjectTagAsync(string project, Guid tagId) =>
        Http.DeleteAsync($"/api/v1/projects/{project}/project-tags/{tagId}", TestContext.Current.CancellationToken);

    public void Dispose() => Http.Dispose();
}
