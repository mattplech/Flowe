// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Security.Cryptography;
using System.Text;
using Flowe.Api.Http;
using Flowe.Application.Common.Results;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Net.Http.Headers;

namespace Flowe.Api.Authentication;

/// <summary>
/// Cross-site request forgery protection for <c>/api</c> (ADR 0010). A request that changes
/// something must come from Flowe's own pages unless it carries a bearer token, which another site
/// can't add; this also protects the sign-in form. A cookie-authenticated one must also repeat the
/// session's CSRF token in a header, which another site can't read.
/// </summary>
internal sealed class CsrfProtection(RequestDelegate next, IOptions<PublicUrlOptions> publicUrl)
{
    public const string TokenHeader = "X-CSRF-Token";

    public Task InvokeAsync(HttpContext http)
    {
        if (!http.Request.Path.StartsWithSegments(ApiPaths.Root) || IsSafe(http.Request.Method))
        {
            return next(http);
        }

        if (!HasBearerToken(http.Request) && !ComesFromOwnPages(http.Request))
        {
            return ApiResults.Problem(Errors.CrossOriginRequest, http).ExecuteAsync(http);
        }

        if (http.Features.Get<SessionFeature>() is { } session && !CarriesToken(http.Request, session.Session.CsrfToken))
        {
            return ApiResults.Problem(Errors.CsrfTokenInvalid, http).ExecuteAsync(http);
        }

        return next(http);
    }

    private static bool IsSafe(string method) => HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method);

    private static bool HasBearerToken(HttpRequest request) =>
        request.Headers[HeaderNames.Authorization].ToString().StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase);

    /// <summary>Browsers always send <c>Origin</c> on these requests; where one omits it, <c>Sec-Fetch-Site</c> decides.</summary>
    private bool ComesFromOwnPages(HttpRequest request) =>
        request.Headers[HeaderNames.Origin].ToString() is { Length: > 0 } origin
            ? string.Equals(origin, publicUrl.Value.Origin, StringComparison.OrdinalIgnoreCase)
            : request.Headers["Sec-Fetch-Site"].ToString() == "same-origin";

    private static bool CarriesToken(HttpRequest request, string expected) =>
        CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(request.Headers[TokenHeader].ToString()),
            Encoding.UTF8.GetBytes(expected));
}
