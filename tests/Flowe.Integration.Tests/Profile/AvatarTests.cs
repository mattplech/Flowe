// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using System.Text.Json;
using Flowe.Integration.Tests.TestHost;
using SkiaSharp;

namespace Flowe.Integration.Tests.Profile;

/// <summary>
/// Requirements §6.1 and ADR 0019: avatars are checked by content, cropped on the server, stored as
/// WebP at 256 and 64 pixels, and served with headers that keep them from running anything.
/// </summary>
public sealed class AvatarTests(FloweApp app) : IClassFixture<FloweApp>, IAsyncLifetime
{
    /// <summary>A valid GIF, a format browsers show but avatars don't take.</summary>
    private static readonly byte[] OnePixelGif =
    [
        0x47, 0x49, 0x46, 0x38, 0x39, 0x61, 0x01, 0x00, 0x01, 0x00, 0x80, 0x00, 0x00, 0xFF, 0xFF, 0xFF, 0x00, 0x00, 0x00,
        0x21, 0xF9, 0x04, 0x01, 0x00, 0x00, 0x00, 0x00, 0x2C, 0x00, 0x00, 0x00, 0x00, 0x01, 0x00, 0x01, 0x00, 0x00,
        0x02, 0x02, 0x44, 0x01, 0x00, 0x3B,
    ];

    public async ValueTask InitializeAsync() => await app.EnsureSetUpAsync();

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    [Fact]
    public async Task The_chosen_square_is_stored_in_two_sizes()
    {
        using var browser = await SignedInAsNewUserAsync("square");

        // The right half of a 400 by 200 picture: all blue.
        using var response = await browser.UploadAvatarAsync(TestImages.Halves(400, 200, SKEncodedImageFormat.Jpeg), 200, 0, 200, "photo.jpg");

        var avatar = (await AuthorizationMatrixApp.ReadJsonAsync(response, HttpStatusCode.OK)).GetProperty("avatar");
        var large = await DownloadAsync(browser, avatar.GetProperty("fileId").GetGuid());
        var small = await DownloadAsync(browser, avatar.GetProperty("thumbnailFileId").GetGuid());
        TestImages.SizeOf(large).ShouldBe((256, 256));
        TestImages.SizeOf(small).ShouldBe((64, 64));
        IsBlue(TestImages.CentreOf(large)).ShouldBeTrue();
        (await browser.GetSessionAsync()).GetProperty("user").GetProperty("avatar").GetProperty("fileId").GetGuid()
            .ShouldBe(avatar.GetProperty("fileId").GetGuid());
    }

    [Fact]
    public async Task Avatars_are_served_as_sandboxed_images_that_may_be_cached_for_good()
    {
        using var browser = await SignedInAsNewUserAsync("headers");
        var (fileId, _) = await browser.SetAvatarAsync();

        using var response = await browser.GetFileAsync(fileId);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.MediaType.ShouldBe("image/webp");
        var caching = response.Headers.CacheControl!;
        caching.Private.ShouldBeTrue();
        caching.NoStore.ShouldBeFalse();
        caching.MaxAge.ShouldBe(TimeSpan.FromDays(365));
        caching.Extensions.Select(extension => extension.Name).ShouldBe(["immutable"]);
        response.Headers.GetValues("Content-Security-Policy").Single().ShouldContain("sandbox");
        response.Headers.GetValues("Content-Security-Policy").Single().ShouldContain("default-src 'none'");
        response.Headers.GetValues("X-Content-Type-Options").Single().ShouldBe("nosniff");
        response.Content.Headers.ContentDisposition!.DispositionType.ShouldBe("inline");
    }

    [Fact]
    public async Task Pages_keep_their_own_policy_and_other_API_responses_stay_uncached()
    {
        using var browser = await SignedInAsNewUserAsync("pages");

        using var session = await browser.Http.GetAsync("/api/v1/session", TestContext.Current.CancellationToken);

        session.Headers.CacheControl!.NoStore.ShouldBeTrue();
        session.Headers.GetValues("Content-Security-Policy").Single().ShouldNotContain("sandbox");
    }

    [Fact]
    public async Task Any_signed_in_user_sees_an_avatar_and_nobody_else_does()
    {
        using var owner = await SignedInAsNewUserAsync("seen");
        using var colleague = await SignedInAsNewUserAsync("colleague");
        var (fileId, _) = await owner.SetAvatarAsync();

        using var stranger = app.CreateBrowser();
        using var asColleague = await colleague.GetFileAsync(fileId);
        using var anonymous = await stranger.GetFileAsync(fileId);

        asColleague.StatusCode.ShouldBe(HttpStatusCode.OK);
        anonymous.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task A_new_avatar_deletes_the_one_it_replaces()
    {
        using var browser = await SignedInAsNewUserAsync("replaced");
        var (oldFile, oldThumbnail) = await browser.SetAvatarAsync();

        var (newFile, _) = await browser.SetAvatarAsync();

        newFile.ShouldNotBe(oldFile);
        (await browser.GetFileAsync(oldFile)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        (await browser.GetFileAsync(oldThumbnail)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        File.Exists(AvatarPath(oldFile)).ShouldBeFalse();
        File.Exists(AvatarPath(oldThumbnail)).ShouldBeFalse();
        File.Exists(AvatarPath(newFile)).ShouldBeTrue();
    }

    [Fact]
    public async Task Removing_the_avatar_brings_back_the_initials_and_deletes_its_files()
    {
        using var browser = await SignedInAsNewUserAsync("removed");
        var (fileId, thumbnailId) = await browser.SetAvatarAsync();

        using var response = await browser.RemoveAvatarAsync();

        (await AuthorizationMatrixApp.ReadJsonAsync(response, HttpStatusCode.OK)).GetProperty("avatar").ValueKind.ShouldBe(JsonValueKind.Null);
        (await browser.GetFileAsync(fileId)).StatusCode.ShouldBe(HttpStatusCode.NotFound);
        File.Exists(AvatarPath(fileId)).ShouldBeFalse();
        File.Exists(AvatarPath(thumbnailId)).ShouldBeFalse();
    }

    [Fact]
    public async Task The_type_comes_from_the_content_not_the_file_name()
    {
        using var browser = await SignedInAsNewUserAsync("disguised");
        var filesBefore = CountAvatarFiles();

        using var text = await browser.UploadAvatarAsync("<script>alert(1)</script>"u8.ToArray(), 0, 0, 1, "avatar.png");
        using var gif = await browser.UploadAvatarAsync(OnePixelGif, 0, 0, 1, "avatar.webp");

        (await FieldErrorAsync(text, "file")).ShouldBe("unsupported_type");
        (await FieldErrorAsync(gif, "file")).ShouldBe("unsupported_type");
        CountAvatarFiles().ShouldBe(filesBefore);
    }

    [Fact]
    public async Task An_image_that_claims_more_than_50_megapixels_is_refused_from_its_header()
    {
        using var browser = await SignedInAsNewUserAsync("bomb");

        using var response = await browser.UploadAvatarAsync(TestImages.PngHeaderClaiming(10_000, 10_000), 0, 0, 100);

        (await FieldErrorAsync(response, "file")).ShouldBe("too_many_pixels");
    }

    [Fact]
    public async Task A_square_outside_the_image_is_refused()
    {
        using var browser = await SignedInAsNewUserAsync("outside");

        using var response = await browser.UploadAvatarAsync(TestImages.Halves(100, 80), 0, 0, 100);

        (await FieldErrorAsync(response, "crop")).ShouldBe("outside_image");
    }

    [Fact]
    public async Task The_square_is_chosen_in_the_image_as_its_camera_turned_it()
    {
        using var browser = await SignedInAsNewUserAsync("turned");

        // Stored 200 wide and 100 high, red left and blue right; EXIF orientation 6 turns it a quarter
        // clockwise, to 100 wide and 200 high, red on top. The lower square is blue, and lies outside
        // the stored image: only the turned one has it.
        var rotated = WithExifOrientation(TestImages.Halves(200, 100, SKEncodedImageFormat.Jpeg), orientation: 6);
        using var response = await browser.UploadAvatarAsync(rotated, 0, 100, 100, "phone.jpg");

        var avatar = (await AuthorizationMatrixApp.ReadJsonAsync(response, HttpStatusCode.OK)).GetProperty("avatar");
        IsBlue(TestImages.CentreOf(await DownloadAsync(browser, avatar.GetProperty("fileId").GetGuid()))).ShouldBeTrue();
    }

    [Fact]
    public async Task An_upload_that_isnt_a_form_is_refused_like_any_body_of_the_wrong_type()
    {
        using var browser = await SignedInAsNewUserAsync("notform");

        using var content = new StringContent("{}", System.Text.Encoding.UTF8, "application/json");
        using var response = await browser.Http.PutAsync("/api/v1/me/avatar", content, TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.UnsupportedMediaType);
    }

    private async Task<Browser> SignedInAsNewUserAsync(string username)
    {
        var user = await app.CreateUserAsync(username);
        var browser = app.CreateBrowser();
        await browser.SignInAsync(user);
        return browser;
    }

    private static async Task<byte[]> DownloadAsync(Browser browser, Guid fileId)
    {
        using var response = await browser.GetFileAsync(fileId);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await response.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<string?> FieldErrorAsync(HttpResponseMessage response, string field)
    {
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        return (await response.ReadProblemAsync()).GetProperty("errors").GetProperty(field)[0].GetProperty("code").GetString();
    }

    private static bool IsBlue(SKColor color) => color.Blue > 200 && color.Red < 60;

    private string AvatarPath(Guid fileId) => Path.Combine(app.FilesDirectory, "avatar", fileId.ToString("D"));

    private int CountAvatarFiles() =>
        Directory.Exists(Path.Combine(app.FilesDirectory, "avatar")) ? Directory.GetFiles(Path.Combine(app.FilesDirectory, "avatar")).Length : 0;

    /// <summary>Puts an EXIF segment with the given orientation right after a JPEG's start marker.</summary>
    private static byte[] WithExifOrientation(byte[] jpeg, ushort orientation)
    {
        byte[] exif =
        [
            0xFF, 0xE1, 0x00, 0x22, // APP1, length 34
            (byte)'E', (byte)'x', (byte)'i', (byte)'f', 0, 0,
            (byte)'M', (byte)'M', 0x00, 0x2A, 0x00, 0x00, 0x00, 0x08, // big-endian TIFF header, first IFD at 8
            0x00, 0x01, // one entry
            0x01, 0x12, 0x00, 0x03, 0x00, 0x00, 0x00, 0x01, (byte)(orientation >> 8), (byte)orientation, 0x00, 0x00, // Orientation, SHORT
            0x00, 0x00, 0x00, 0x00, // no next IFD
        ];
        return [.. jpeg[..2], .. exif, .. jpeg[2..]];
    }
}
