// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text.Json;
using System.Text.Json.Serialization;
using Flowe.Api.Authentication;
using Flowe.Api.Http;
using Flowe.Api.OpenApi;
using Flowe.Api.Transport;
using Flowe.Api.V1.Activity;
using Flowe.Api.V1.Admin;
using Flowe.Api.V1.Boards;
using Flowe.Api.V1.Columns;
using Flowe.Api.V1.Files;
using Flowe.Api.V1.Members;
using Flowe.Api.V1.Profile;
using Flowe.Api.V1.Projects;
using Flowe.Api.V1.Registration;
using Flowe.Api.V1.Setup;
using Flowe.Api.V1.Tags;
using Flowe.Api.V1.Tasks;
using Flowe.Api.V1.Trash;
using Flowe.Application.Common.Actors;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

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
        services.AddOptions<TrustedProxiesOptions>().Bind(configuration).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ForwardedHeadersOptions>().Configure<IOptions<TrustedProxiesOptions>>(static (forwarded, proxies) =>
        {
            // The client's address and scheme; never the host, which the public URL decides.
            forwarded.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

            // Walks a chain of trusted proxies and stops at the first sender that isn't one.
            forwarded.ForwardLimit = null;
            forwarded.KnownProxies.Clear();
            forwarded.KnownIPNetworks.Clear();
            foreach (var network in proxies.Value.Networks)
            {
                forwarded.KnownIPNetworks.Add(network);
            }
        });

        // Numbers are numbers: no strings that happen to contain digits, in requests or in the contract.
        // Enums are camelCase strings, and timestamps are in the user's time zone (architecture: REST API).
        services.AddHttpContextAccessor();
        services.AddOptions<JsonOptions>().Configure<IHttpContextAccessor>((options, httpContextAccessor) =>
        {
            options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict;
            options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false));
            options.SerializerOptions.Converters.Add(new UserTimeJsonConverter(httpContextAccessor));
            options.SerializerOptions.Converters.Add(new PatchValueJsonConverterFactory());
        });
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

    /// <summary>
    /// First in the pipeline: the client's address and scheme from <c>X-Forwarded-For</c> and
    /// <c>X-Forwarded-Proto</c>, believed only from <see cref="TrustedProxiesOptions"/>, so that the
    /// per-IP limits, the logs and the HTTPS redirect see the real client (ADR 0040).
    /// </summary>
    public static IApplicationBuilder UseTrustedProxies(this IApplicationBuilder app)
    {
        app.UseMiddleware<UntrustedProxyWarning>();

        // With no known proxies, ASP.NET Core's middleware believes every sender, so it runs only
        // when some are configured.
        if (app.ApplicationServices.GetRequiredService<IOptions<TrustedProxiesOptions>>().Value.Networks.Count > 0)
        {
            app.UseForwardedHeaders();
        }

        return app;
    }

    /// <summary>Requests for any host name but the public URL's are refused (ADR 0040).</summary>
    public static IApplicationBuilder UseHostFilter(this IApplicationBuilder app) =>
        app.UseMiddleware<HostFilter>();

    /// <summary>Plain HTTP is redirected to the public URL when it is HTTPS.</summary>
    public static IApplicationBuilder UseHttpsRedirect(this IApplicationBuilder app) =>
        app.UseMiddleware<HttpsRedirect>();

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
        version1.MapProjectEndpoints();
        version1.MapBoardEndpoints();
        version1.MapColumnEndpoints();
        version1.MapTagEndpoints();
        version1.MapTrashEndpoints();
        version1.MapTaskEndpoints();
        version1.MapMemberEndpoints();
        version1.MapActivityEndpoints();
        version1.MapSessionEndpoints();
        version1.MapRegistrationEndpoints();
        version1.MapInviteEndpoints();
        version1.MapProfileEndpoints();
        version1.MapFileEndpoints();

        // Requires a signed-in user like the rest of the API (requirements §4.3).
        endpoints.MapOpenApi($"{ApiPaths.Root}/{{documentName}}/openapi.json").RequireAuthorization();
    }
}
