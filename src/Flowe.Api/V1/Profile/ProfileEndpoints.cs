// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Flowe.Api.Http;
using Flowe.Application.Accounts.GetCurrentSession;
using Flowe.Application.Common.Requests;
using Flowe.Application.Common.Results;
using Flowe.Application.Files;
using Flowe.Application.Profile.RemoveAvatar;
using Flowe.Application.Profile.UpdatePreferences;
using Flowe.Application.Profile.UpdateProfile;
using Flowe.Application.Profile.UploadAvatar;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Routing;

namespace Flowe.Api.V1.Profile;

/// <summary>
/// The signed-in user's own profile and settings (requirements §13.3). Each change answers with the
/// user as they are now, as <c>GET /api/v1/session</c> gives it.
/// </summary>
internal static class ProfileEndpoints
{
    /// <summary>Room for the form's other fields and boundaries around the file.</summary>
    private const long FormOverheadBytes = 64 * 1024;

    public static void MapProfileEndpoints(this IEndpointRouteBuilder api)
    {
        var group = api.MapGroup("/me").WithTags("Profile");

        group.MapPatch("/profile", UpdateProfileAsync)
            .WithName("UpdateProfile")
            .WithSummary("Changes the signed-in user's display name.")
            .Produces<CurrentUser>()
            .ProducesErrors(400, 401, 403, 409, 429, 503);

        group.MapPatch("/preferences", UpdatePreferencesAsync)
            .WithName("UpdatePreferences")
            .WithSummary("Changes the signed-in user's appearance and regional settings; a field left out stays as it is.")
            .WithDescription("The time zone, an IANA ID such as Europe/Prague, decides the offset of every time the API writes for the user, and how times without an offset are read.")
            .Produces<CurrentUser>()
            .ProducesErrors(400, 401, 403, 409, 429, 503);

        group.MapPut("/avatar", UploadAvatarAsync)
            .WithName("UploadAvatar")
            .WithSummary("Gives the signed-in user a new avatar, cut from a JPEG, PNG or WebP image.")
            .WithDescription("A multipart form with the image as file, and the square the avatar shows as cropX, cropY and cropSize, in the image's pixels as it is displayed (turned as its EXIF orientation says). The avatar is stored as WebP at 256 and 64 pixels; the one it replaces is deleted.")
            .Accepts<AvatarUploadForm>("multipart/form-data")
            .Produces<CurrentUser>()
            .ProducesErrors(400, 401, 403, 409, 429, 503);

        group.MapDelete("/avatar", RemoveAvatarAsync)
            .WithName("RemoveAvatar")
            .WithSummary("Removes the signed-in user's avatar; their initials stand in again.")
            .Produces<CurrentUser>()
            .ProducesErrors(401, 403, 409, 429, 503);
    }

    private static async Task<IResult> UpdateProfileAsync(
        UpdateProfile request,
        ICommandHandler<UpdateProfile, CurrentUser> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request, cancellationToken)).ToHttpResult(http, Results.Ok);

    private static async Task<IResult> UpdatePreferencesAsync(
        UpdatePreferences request,
        ICommandHandler<UpdatePreferences, CurrentUser> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(request, cancellationToken)).ToHttpResult(http, Results.Ok);

    /// <summary>
    /// Reads the form itself, after raising the body limit to the configured avatar size, so a
    /// larger upload is cut off while it arrives rather than after it has been buffered.
    /// </summary>
    private static async Task<IResult> UploadAvatarAsync(
        ICommandHandler<UploadAvatar, CurrentUser> handler,
        FileLimits limits,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        if (!http.Request.HasFormContentType)
        {
            return ApiResults.Problem(Errors.MalformedRequest with { Message = "Send the avatar as a multipart form." }, http);
        }

        if (http.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } bodySize)
        {
            bodySize.MaxRequestBodySize = limits.MaxAvatarBytes + FormOverheadBytes;
        }

        IFormCollection form;
        try
        {
            form = await http.Request.ReadFormAsync(cancellationToken);
        }
        catch (BadHttpRequestException exception) when (exception.StatusCode == StatusCodes.Status413PayloadTooLarge)
        {
            return ApiResults.Problem(Application.Profile.ProfileErrors.TooLarge(limits.MaxAvatarBytes), http);
        }
        catch (InvalidDataException)
        {
            return ApiResults.Problem(Errors.MalformedRequest with { Message = "The multipart form can't be read." }, http);
        }

        if (form.Files.GetFile("file") is not { } file)
        {
            return ApiResults.Problem(Application.Profile.ProfileErrors.Empty, http);
        }

        if (!TryReadNumber(form, "cropX", out var cropX) || !TryReadNumber(form, "cropY", out var cropY)
            || !TryReadNumber(form, "cropSize", out var cropSize))
        {
            return ApiResults.Problem(
                Errors.Validation("crop", new FieldError("required", "Send cropX, cropY and cropSize as whole numbers.")),
                http);
        }

        await using var content = file.OpenReadStream();
        return (await handler.HandleAsync(new UploadAvatar(content, cropX, cropY, cropSize), cancellationToken))
            .ToHttpResult(http, Results.Ok);
    }

    private static async Task<IResult> RemoveAvatarAsync(
        ICommandHandler<RemoveAvatar, CurrentUser> handler,
        HttpContext http,
        CancellationToken cancellationToken) =>
        (await handler.HandleAsync(new RemoveAvatar(), cancellationToken)).ToHttpResult(http, Results.Ok);

    private static bool TryReadNumber(IFormCollection form, string name, out int value) =>
        int.TryParse(form[name].ToString(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
}

/// <summary>The avatar upload's form, for the OpenAPI document.</summary>
/// <param name="File">A JPEG, PNG or WebP image.</param>
/// <param name="CropX">The left edge of the square the avatar shows.</param>
/// <param name="CropY">Its top edge.</param>
/// <param name="CropSize">Its side.</param>
internal sealed record AvatarUploadForm(IFormFile File, int CropX, int CropY, int CropSize);
