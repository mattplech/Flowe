// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Api.Http;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Flowe.Api.Transport;

/// <summary>
/// Refuses, with a bare 400, every request whose <c>Host</c> isn't the public URL's host name
/// (architecture: Security, ADR 0040). This defeats DNS rebinding: a page on another site whose
/// name has been pointed at Flowe's address still sends its own name as the host. The port isn't
/// compared, because proxies and published ports change it. <c>/health</c> is exempt: Compose's
/// health check asks for it at <c>localhost</c>, and it reveals nothing but its status code.
/// </summary>
internal sealed class HostFilter(RequestDelegate next, IOptions<PublicUrlOptions> publicUrl)
{
    public Task InvokeAsync(HttpContext http)
    {
        if (http.Request.Path == ApiPaths.Health
            || string.Equals(http.Request.Host.Host, publicUrl.Value.HostName, StringComparison.OrdinalIgnoreCase))
        {
            return next(http);
        }

        http.Response.StatusCode = StatusCodes.Status400BadRequest;
        return Task.CompletedTask;
    }
}
