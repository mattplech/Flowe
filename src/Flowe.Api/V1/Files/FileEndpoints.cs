// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Flowe.Application.Common.Requests;
using Flowe.Application.Files.GetFile;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Net.Http.Headers;

namespace Flowe.Api.V1.Files;

/// <summary>
/// File downloads (architecture: File storage). The host gives these responses a Content Security
/// Policy of their own, <c>sandbox</c>, so a file can never run scripts in Flowe's name.
/// </summary>
internal static class FileEndpoints
{
    /// <summary>A file's address never names other content, so it may be cached for a year.</summary>
    private const string CacheForever = "private, max-age=31536000, immutable";

    public static void MapFileEndpoints(this IEndpointRouteBuilder api)
    {
        api.MapGet("/files/{id:guid}", GetAsync)
            .WithTags("Files")
            .WithName("GetFile")
            .WithSummary("A file's content, such as an avatar, which any signed-in user may see.")
            .WithDescription("A file's content never changes; a new avatar is a new file. Avatars may therefore be cached for good.")
            .Produces<byte[]>(StatusCodes.Status200OK, "image/webp")
            .ProducesErrors(401, 403, 404, 409, 429);
    }

    private static async Task<IResult> GetAsync(
        Guid id,
        IQueryHandler<GetFile, FileDownload> handler,
        HttpContext http,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new GetFile(id), cancellationToken);
        return result.ToHttpResult(http, file =>
        {
            if (file.Immutable)
            {
                // Set before the response starts, so the API's no-store default leaves it alone.
                http.Response.Headers[HeaderNames.CacheControl] = CacheForever;
            }

            // Only images are stored so far; other files will always be downloaded (ADR 0019).
            http.Response.Headers[HeaderNames.ContentDisposition] = "inline";
            return Results.Stream(file.Content, file.ContentType);
        });
    }
}
