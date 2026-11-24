// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json.Serialization;
using Flowe.Api.Authentication;
using Flowe.Api.Http;
using Flowe.Api.OpenApi;
using Flowe.Api.V1.Setup;
using Flowe.Application.Common.Actors;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Flowe.Api;

/// <summary>
/// The presentation layer's services, middleware and endpoints. The host decides where each piece
/// of middleware goes; this class only provides them.
/// </summary>
public static class ApiServiceCollectionExtensions
{
    public static IServiceCollection AddFloweApi(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<PublicUrlOptions>().Bind(configuration).ValidateDataAnnotations();
        services.AddOptions<AnonymousRateLimitOptions>().Bind(configuration).ValidateDataAnnotations().ValidateOnStart();

        // Numbers are numbers: no strings that happen to contain digits, in requests or in the contract.
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
        services.AddHttpContextAccessor();
        services.AddScoped<IRequestContext, HttpRequestContext>();
        services.AddScoped<SessionCookie>();

        services.AddAuthentication(SessionAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, null);
        services.AddAuthorization();
        services.AddRateLimiter(AnonymousRateLimit.Configure);
        services.AddProblemDetails(ProblemDetailsSetup.Configure);
        services.AddOpenApi(FloweOpenApi.Version1, FloweOpenApi.Configure);

        return services;
    }

    /// <summary>API responses carry <c>Cache-Control: no-store</c>.</summary>
    public static IApplicationBuilder UseApiCacheControl(this IApplicationBuilder app) =>
        app.UseMiddleware<NoStoreMiddleware>();

    /// <summary>After authentication, which tells whether the request carries a session cookie.</summary>
    public static IApplicationBuilder UseCsrfProtection(this IApplicationBuilder app) =>
        app.UseMiddleware<CsrfProtection>();

    public static void MapFloweApi(this IEndpointRouteBuilder endpoints)
    {
        var version1 = endpoints.MapGroup(ApiPaths.Version1);
        version1.MapSetupEndpoints();
        version1.MapSessionEndpoints();

        // Requires a signed-in user like the rest of the API (requirements §4.3).
        endpoints.MapOpenApi($"{ApiPaths.Root}/{{documentName}}/openapi.json").RequireAuthorization();
    }
}
