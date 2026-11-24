// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Domain.Settings;

namespace Flowe.Domain.Tests.Settings;

/// <summary>Requirements §6.2: setup completes once, and setup mode can never return.</summary>
public sealed class SystemSettingsTests
{
    [Fact]
    public void Completing_setup_records_when_and_raises_an_event()
    {
        var settings = NewSettings();
        var superAdmin = TestData.SuperAdmin();

        var result = settings.CompleteSetup(superAdmin, TestData.Now);

        result.IsSuccess.ShouldBeTrue();
        settings.SetupCompletedAt.ShouldBe(TestData.Now);
        settings.PullEvents().ShouldBe([new SetupCompleted(superAdmin.Id)]);
    }

    [Fact]
    public void Setup_completes_only_once()
    {
        var settings = NewSettings();
        settings.CompleteSetup(TestData.SuperAdmin(), TestData.Now);
        settings.PullEvents();

        var second = settings.CompleteSetup(TestData.SuperAdmin(), TestData.Now.AddMinutes(1));

        second.Error.ShouldBe(SystemSettings.SetupAlreadyCompleted);
        settings.SetupCompletedAt.ShouldBe(TestData.Now);
        settings.PullEvents().ShouldBeEmpty();
    }

    /// <summary>The one row is created by a migration and loaded by EF Core, never constructed by code.</summary>
    private static SystemSettings NewSettings() =>
        (SystemSettings)Activator.CreateInstance(typeof(SystemSettings), nonPublic: true)!;
}
