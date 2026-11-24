// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Net;
using Flowe.Application.Common.Actors;
using Microsoft.AspNetCore.Http;
using Microsoft.Net.Http.Headers;

namespace Flowe.Api.Http;

/// <summary>Where the current HTTP request came from. Background jobs have no HTTP request, so both are empty for them.</summary>
internal sealed class HttpRequestContext(IHttpContextAccessor httpContextAccessor) : IRequestContext
{
    public IPAddress? IpAddress => httpContextAccessor.HttpContext?.Connection.RemoteIpAddress is { } address
        ? address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address
        : null;

    public string? UserAgent =>
        httpContextAccessor.HttpContext?.Request.Headers[HeaderNames.UserAgent].ToString() is { Length: > 0 } userAgent
            ? userAgent
            : null;
}
