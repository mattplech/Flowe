// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Flowe.Api.Http;

/// <summary>
/// API responses are never cached, so a shared computer's browser cache keeps no data and no CSRF
/// token (architecture: REST API, Transport details). The one exception, avatars, sets its own
/// caching before the response starts, and keeps it.
/// </summary>
internal sealed class NoStoreMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext http)
    {
        if (http.Request.Path.StartsWithSegments(ApiPaths.Root))
        {
            http.Response.OnStarting(() =>
            {
                if (!http.Response.Headers.ContainsKey(HeaderNames.CacheControl))
                {
                    http.Response.Headers[HeaderNames.CacheControl] = "no-store";
                }
                return Task.CompletedTask;
            });
        }

        return next(http);
    }
}
