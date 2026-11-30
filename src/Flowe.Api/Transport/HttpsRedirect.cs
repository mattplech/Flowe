// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Extensions;
using Microsoft.Extensions.Options;

namespace Flowe.Api.Transport;

/// <summary>
/// When the public URL is HTTPS, a request that arrived over plain HTTP, directly or through a
/// trusted proxy, is redirected to the same path at the public URL with 308, which keeps the
/// method and body (architecture: Deployment and operations). A password is therefore never typed
/// into a page loaded over HTTP. <c>/health</c> is exempt: Compose's health check asks for it over
/// plain HTTP inside the container.
/// </summary>
internal sealed class HttpsRedirect(RequestDelegate next, IOptions<PublicUrlOptions> publicUrl)
{
    public Task InvokeAsync(HttpContext http)
    {
        var url = publicUrl.Value;
        if (!url.IsHttps || http.Request.IsHttps || http.Request.Path == ApiPaths.Health)
        {
            return next(http);
        }

        http.Response.StatusCode = StatusCodes.Status308PermanentRedirect;
        http.Response.Headers.Location = UriHelper.BuildAbsolute(
            Uri.UriSchemeHttps, url.Authority, http.Request.PathBase, http.Request.Path, http.Request.QueryString);
        return Task.CompletedTask;
    }
}
