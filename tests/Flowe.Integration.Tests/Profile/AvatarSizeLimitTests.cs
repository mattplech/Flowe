// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Integration.Tests.TestHost;

namespace Flowe.Integration.Tests.Profile;

/// <summary>Architecture: File storage. Avatars larger than <c>FLOWE_MAX_AVATAR_SIZE_MB</c> are refused while they arrive.</summary>
public sealed class AvatarSizeLimitTests(SmallAvatarLimitFloweApp app) : IClassFixture<SmallAvatarLimitFloweApp>, IAsyncLifetime
{
    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task An_avatar_over_the_limit_is_refused_on_its_field()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);

        using var response = await browser.UploadAvatarAsync(new byte[1_600_000], 0, 0, 10);

        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        (await response.ReadProblemAsync()).GetProperty("errors").GetProperty("file")[0].GetProperty("code").GetString().ShouldBe("too_large");
    }

    [Fact]
    public async Task An_avatar_just_under_the_limit_reaches_the_content_check()
    {
        using var browser = app.CreateBrowser();
        await browser.SignInAsync(FloweApp.SuperAdmin);

        using var response = await browser.UploadAvatarAsync(new byte[1_000_000], 0, 0, 10);

        (await response.ReadProblemAsync()).GetProperty("errors").GetProperty("file")[0].GetProperty("code").GetString().ShouldBe("unsupported_type");
    }
}
