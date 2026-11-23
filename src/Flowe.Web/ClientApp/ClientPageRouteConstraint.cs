// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Web.ClientApp;

/// <summary>
/// Matches the paths of the web app's pages: everything except the paths the server answers
/// itself (requirements §4.3). An unknown API or MCP path therefore answers 404, not the app's HTML.
/// </summary>
internal sealed class ClientPageRouteConstraint : IRouteConstraint
{
    private static readonly string[] ServerPaths = ["api", "hubs", "mcp", "oauth", ".well-known", "health"];

    public bool Match(
        HttpContext? httpContext,
        IRouter? route,
        string routeKey,
        RouteValueDictionary values,
        RouteDirection routeDirection)
    {
        if (values[routeKey] is not string path)
        {
            return true;
        }

        var firstSegment = path.Split('/', 2)[0];
        return !ServerPaths.Contains(firstSegment, StringComparer.OrdinalIgnoreCase);
    }
}
