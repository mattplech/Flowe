// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Flowe.Api.Http;

/// <summary>
/// API responses are never cached, so a shared computer's browser cache keeps no data and no CSRF
/// token (architecture: REST API, Transport details).
/// </summary>
internal sealed class NoStoreMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext http)
    {
        if (http.Request.Path.StartsWithSegments(ApiPaths.Root))
        {
            http.Response.OnStarting(() =>
            {
                http.Response.Headers[HeaderNames.CacheControl] = "no-store";
                return Task.CompletedTask;
            });
        }

        return next(http);
    }
}
