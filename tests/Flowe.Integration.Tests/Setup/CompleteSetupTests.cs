// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Flowe.Application.Logs;
using Flowe.Integration.Tests.TestHost;
using Microsoft.EntityFrameworkCore;

namespace Flowe.Integration.Tests.Setup;

/// <summary>Requirements §6.2: setup creates the first Super Admin, once, and setup mode never returns.</summary>
public sealed class CompleteSetupTests(FloweApp app) : IClassFixture<FloweApp>
{
    [Fact]
    public async Task Setup_creates_the_Super_Admin_once_and_ends_setup_mode()
    {
        using var browser = app.CreateBrowser();
        var setupCode = app.EnterSetupMode();

        using var first = await browser.CompleteSetupAsync(setupCode, FloweApp.SuperAdmin);
        using var second = await browser.CompleteSetupAsync(setupCode, FloweApp.SuperAdmin with { Username = "petr" });
        var status = await browser.Http.GetFromJsonAsync<JsonElement>("/api/v1/system/status", TestContext.Current.CancellationToken);

        first.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        second.StatusCode.ShouldBe(HttpStatusCode.Conflict);
        (await second.ReadErrorCodeAsync()).ShouldBe("setup.already_completed");
        status.GetProperty("setupRequired").GetBoolean().ShouldBeFalse();

        // The new Super Admin signs in with the password chosen at setup.
        await browser.SignInAsync(FloweApp.SuperAdmin);
        var session = await browser.GetSessionAsync();
        session.GetProperty("user").GetProperty("username").GetString().ShouldBe("jana");
        session.GetProperty("user").GetProperty("displayName").GetString().ShouldBe("Jana Nováková");

        // Completing setup is audited, with the Super Admin's rank as the target's.
        var entry = await app.QueryAsAppAsync(db => db.AuditLog.SingleAsync(
            entry => entry.Action == AuditActions.SetupCompleted, TestContext.Current.CancellationToken));
        entry.ActorUserId.ShouldBeNull();
        entry.TargetUsername.ShouldBe("jana");
        entry.TargetRank.ShouldBe(3);
    }
}
