// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Invites;

/// <summary>
/// Requirements §6.3, §6.4 and §6.7: invite links in the admin area, registration with them,
/// and re-authentication before creating one. The clock is fake, so no test waits for real time.
/// </summary>
public sealed class InviteLinkTests(FakeClockFloweApp app) : IClassFixture<FakeClockFloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task An_invite_link_carries_its_token_after_the_hash_sign()
    {
        using var admin = await SignInAsync(FloweApp.SuperAdmin);

        using var response = await admin.TryCreateInviteLinkAsync(expiresInDays: 3);

        response.StatusCode.ShouldBe(HttpStatusCode.Created);
        var link = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        link.GetProperty("url").GetString()!.ShouldMatch("^https://flowe\\.test/register#invite=[A-Za-z0-9_-]{43}$");
        DateTimeOffset.Parse(link.GetProperty("expiresAt").GetString()!, System.Globalization.CultureInfo.InvariantCulture)
            .ShouldBe(app.FakeClock.GetUtcNow().AddDays(3), TimeSpan.FromSeconds(1));
    }

    [Fact]
    public async Task A_link_registers_one_account_once_and_is_listed_as_used()
    {
        using var admin = await SignInAsync(FloweApp.SuperAdmin);
        var (id, token) = await admin.CreateInviteLinkAsync();
        using var visitor = app.CreateBrowser();
        var lena = new TestUser("lena", "Lena Fischer", "violet pinecone harbor");

        (await ReadUsableAsync(visitor, token)).ShouldBeTrue();
        using (var registered = await visitor.RegisterAsync(lena, token))
        {
            registered.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        (await ReadUsableAsync(visitor, token)).ShouldBeFalse();
        using (var again = await visitor.RegisterAsync(lena with { Username = "lena2" }, token))
        {
            again.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await again.ReadErrorCodeAsync()).ShouldBe("registration.invitation_only");
        }

        var invites = await ReadInvitesAsync(admin);
        invites.GetProperty("active").EnumerateArray().ShouldNotContain(invite => invite.GetProperty("id").GetGuid() == id);
        var used = invites.GetProperty("used").EnumerateArray().Single(invite => invite.GetProperty("id").GetGuid() == id);
        used.GetProperty("usedBy").GetProperty("username").GetString().ShouldBe("lena");
        used.GetProperty("createdBy").GetProperty("username").GetString().ShouldBe("jana");

        var entry = await app.QueryAsAppAsync(db => db.AuditLog.SingleAsync(
            entry => entry.Action == AuditActions.UserRegistered && entry.TargetUsername == "lena", TestContext.Current.CancellationToken));
        entry.ActorUserId.ShouldBeNull();
        entry.Changes.ShouldNotBeNull().ShouldContain(id.ToString());
    }

    [Fact]
    public async Task A_registered_user_signs_in_with_the_User_role()
    {
        using var admin = await SignInAsync(FloweApp.SuperAdmin);
        var (_, token) = await admin.CreateInviteLinkAsync();
        var tom = new TestUser("tom", "Tom Reyes", "violet pinecone harbor");
        using (var visitor = app.CreateBrowser())
        using (var registered = await visitor.RegisterAsync(tom, token))
        {
            registered.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var browser = await SignInAsync(tom);
        var user = (await browser.GetSessionAsync()).GetProperty("user");

        user.GetProperty("displayName").GetString().ShouldBe("Tom Reyes");
        user.GetProperty("systemPermissions").GetArrayLength().ShouldBe(0);
        (await admin.GetSessionAsync()).GetProperty("user").GetProperty("systemPermissions").EnumerateArray()
            .Select(permission => permission.GetString()).ShouldContain("manageInvites");
    }

    [Fact]
    public async Task Registration_without_a_link_is_refused_while_registration_is_by_invitation()
    {
        using var visitor = app.CreateBrowser();

        using var response = await visitor.RegisterAsync(new TestUser("mira", "Mira", "violet pinecone harbor"), inviteToken: null);

        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await response.ReadErrorCodeAsync()).ShouldBe("registration.invitation_only");
    }

    [Fact]
    public async Task A_taken_username_is_reported_on_its_field_and_leaves_the_link_usable()
    {
        using var admin = await SignInAsync(FloweApp.SuperAdmin);
        var (_, token) = await admin.CreateInviteLinkAsync();
        using var visitor = app.CreateBrowser();

        using var response = await visitor.RegisterAsync(new TestUser("JANA", "Not Jana", "violet pinecone harbor"), token);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var problem = await response.ReadProblemAsync();
        problem.GetProperty("code").GetString().ShouldBe("user.username_taken");
        problem.GetProperty("errors").GetProperty("username")[0].GetProperty("code").GetString().ShouldBe("taken");
        (await ReadUsableAsync(visitor, token)).ShouldBeTrue();
    }

    [Fact]
    public async Task Revoking_deletes_an_unused_link_and_refuses_a_used_one()
    {
        using var admin = await SignInAsync(FloweApp.SuperAdmin);
        var (unused, unusedToken) = await admin.CreateInviteLinkAsync();
        var (used, usedToken) = await admin.CreateInviteLinkAsync();
        using (var visitor = app.CreateBrowser())
        using (var registered = await visitor.RegisterAsync(new TestUser("ana", "Ana López", "violet pinecone harbor"), usedToken))
        {
            registered.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var revoked = await admin.RevokeInviteLinkAsync(unused))
        {
            revoked.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using (var again = await admin.RevokeInviteLinkAsync(unused))
        {
            (await again.ReadErrorCodeAsync()).ShouldBe("invite.not_found");
        }

        using (var usedRevoke = await admin.RevokeInviteLinkAsync(used))
        {
            usedRevoke.StatusCode.ShouldBe(HttpStatusCode.Conflict);
            (await usedRevoke.ReadErrorCodeAsync()).ShouldBe("invite.already_used");
        }

        using var anyone = app.CreateBrowser();
        (await ReadUsableAsync(anyone, unusedToken)).ShouldBeFalse();
        var revocations = await app.QueryAsAppAsync(db => db.AuditLog
            .Where(entry => entry.Action == AuditActions.InviteLinkRevoked)
            .Select(entry => entry.Changes)
            .ToListAsync(TestContext.Current.CancellationToken));
        revocations.Count(changes => changes!.Contains(unused.ToString(), StringComparison.Ordinal)).ShouldBe(1);
    }

    [Fact]
    public async Task Listing_invites_is_audited_and_needs_ManageInvites()
    {
        using var admin = await SignInAsync(FloweApp.SuperAdmin);
        var before = await CountAuditAsync(AuditActions.InvitesListed);

        await ReadInvitesAsync(admin);

        (await CountAuditAsync(AuditActions.InvitesListed)).ShouldBe(before + 1);

        using var user = await SignInAsync(await app.CreateUserAsync("viewerofinvites"));
        using var refused = await user.ListInvitesAsync();
        refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
        (await refused.ReadErrorCodeAsync()).ShouldBe("access.forbidden");
        (await CountAuditAsync(AuditActions.InvitesListed)).ShouldBe(before + 1);
    }

    [Fact]
    public async Task Creating_a_link_needs_the_password_again_after_15_minutes()
    {
        using var admin = await SignInAsync(FloweApp.SuperAdmin);
        app.FakeClock.Advance(TimeSpan.FromMinutes(15));

        using (var refused = await admin.TryCreateInviteLinkAsync())
        {
            refused.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
            (await refused.ReadErrorCodeAsync()).ShouldBe("auth.reauthentication_required");
        }

        using (var wrong = await admin.ReauthenticateAsync("not the password"))
        {
            wrong.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
            (await wrong.ReadProblemAsync()).GetProperty("errors").GetProperty("password")[0].GetProperty("code").GetString()
                .ShouldBe("wrong_password");
        }

        using (var confirmed = await admin.ReauthenticateAsync(FloweApp.SuperAdmin.Password))
        {
            confirmed.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        }

        using var created = await admin.TryCreateInviteLinkAsync();
        created.StatusCode.ShouldBe(HttpStatusCode.Created);
    }

    [Fact]
    public async Task An_expiry_outside_the_presets_is_refused()
    {
        using var admin = await SignInAsync(FloweApp.SuperAdmin);

        using var response = await admin.TryCreateInviteLinkAsync(expiresInDays: 10);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).GetProperty("errors").GetProperty("expiresInDays")[0].GetProperty("code").GetString()
            .ShouldBe("not_allowed");
    }

    [Fact]
    public async Task Expired_links_stop_working_and_the_cleanup_job_deletes_the_unused_ones()
    {
        using var admin = await SignInAsync(FloweApp.SuperAdmin);
        var (expiring, token) = await admin.CreateInviteLinkAsync(expiresInDays: 1);

        app.FakeClock.Advance(TimeSpan.FromDays(1));
        using var visitor = app.CreateBrowser();
        (await ReadUsableAsync(visitor, token)).ShouldBeFalse();

        // The scheduler runs the job again once its hourly interval has passed.
        app.FakeClock.Advance(TimeSpan.FromHours(1));
        await WaitUntilAsync(async () => !await app.QueryAsAppAsync(db =>
            db.InviteLinks.AnyAsync(link => link.Id == expiring, TestContext.Current.CancellationToken)));
    }

    private async Task<Browser> SignInAsync(TestUser user)
    {
        var browser = app.CreateBrowser();
        await browser.SignInAsync(user);
        return browser;
    }

    private static async Task<bool> ReadUsableAsync(Browser browser, string token)
    {
        using var response = await browser.CheckInviteLinkAsync(token);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken)).GetProperty("usable").GetBoolean();
    }

    private static async Task<JsonElement> ReadInvitesAsync(Browser browser)
    {
        using var response = await browser.ListInvitesAsync();
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }

    private Task<int> CountAuditAsync(string action) =>
        app.QueryAsAppAsync(db => db.AuditLog.CountAsync(entry => entry.Action == action, TestContext.Current.CancellationToken));

    private static async Task WaitUntilAsync(Func<Task<bool>> condition)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            if (await condition())
            {
                return;
            }

            await Task.Delay(TimeSpan.FromMilliseconds(100), TestContext.Current.CancellationToken);
        }

        throw new TimeoutException("The condition didn't come true within 10 seconds.");
    }
}
