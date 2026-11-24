// SPDX-License-Identifier: AGPL-3.0-or-later

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Flowe.Api.Authentication;

/// <summary>
/// The session cookie (ADR 0010): only a random token, HttpOnly and SameSite=Lax. Over HTTPS it is
/// also Secure and named with the <c>__Host-</c> prefix, which browsers accept only on secure,
/// host-only cookies; on plain <c>http://localhost</c> neither is possible.
/// </summary>
internal sealed class SessionCookie(IOptions<PublicUrlOptions> publicUrl)
{
    public string Name => publicUrl.Value.IsHttps ? "__Host-flowe_session" : "flowe_session";

    public void Append(HttpResponse response, string token, DateTimeOffset expiresAt) =>
        response.Cookies.Append(Name, token, Options(expiresAt));

    public void Delete(HttpResponse response) => response.Cookies.Delete(Name, Options(expires: null));

    private CookieOptions Options(DateTimeOffset? expires) => new()
    {
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        Path = "/",
        Secure = publicUrl.Value.IsHttps,
        Expires = expires,
    };
}
