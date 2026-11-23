// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Web.ClientApp;

/// <summary>Serves the React app's <c>index.html</c> for every page of the web app (requirements §4.3).</summary>
internal static class ClientAppEndpoints
{
    private const string PageConstraint = "clientPage";

    public static IServiceCollection AddClientApp(this IServiceCollection services) =>
        services.Configure<RouteOptions>(options =>
            options.SetParameterPolicy<ClientPageRouteConstraint>(PageConstraint));

    /// <summary>Paths that look like files are left alone, so a missing script or image is a 404, not HTML.</summary>
    public static void MapClientApp(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapFallbackToFile($"{{*path:nonfile:{PageConstraint}}}", "index.html");
}
