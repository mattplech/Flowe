// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Web.Hosting;

/// <summary>
/// The HTTP security headers of the architecture's Security section, on every response. The
/// Content Security Policy allows no inline scripts and nothing from other origins; the web app's
/// fonts, scripts and stylesheets are served by Flowe itself. Inline styles are allowed, so
/// libraries such as React Aria can inject theirs (ADR 0034). HSTS goes on HTTPS responses only,
/// for one year, without <c>includeSubDomains</c> or <c>preload</c>: Flowe may run on a subdomain
/// of a domain whose other sites still use HTTP (ADR 0040).
/// </summary>
internal static class SecurityHeaders
{
    private const int OneYearInSeconds = 365 * 24 * 60 * 60;

    public static IApplicationBuilder UseFloweSecurityHeaders(this IApplicationBuilder app) =>
        app.UseSecurityHeaders(new HeaderPolicyCollection()
            .AddStrictTransportSecurityMaxAge(OneYearInSeconds)
            .AddContentTypeOptionsNoSniff()
            .AddReferrerPolicyNoReferrer()
            .AddCrossOriginOpenerPolicy(policy => policy.SameOrigin())
            .AddPermissionsPolicy(policy =>
            {
                policy.AddAccelerometer().None();
                policy.AddCamera().None();
                policy.AddGeolocation().None();
                policy.AddGyroscope().None();
                policy.AddMagnetometer().None();
                policy.AddMicrophone().None();
                policy.AddPayment().None();
                policy.AddUsb().None();
            })
            .AddContentSecurityPolicy(policy =>
            {
                policy.AddDefaultSrc().Self();
                policy.AddScriptSrc().Self();
                policy.AddStyleSrc().Self().UnsafeInline();
                policy.AddImgSrc().Self().Data().Blob();
                policy.AddConnectSrc().Self();
                policy.AddFontSrc().Self();
                policy.AddFrameAncestors().None();
                policy.AddBaseUri().None();
                policy.AddFormAction().Self();
            })
            .RemoveServerHeader());
}
