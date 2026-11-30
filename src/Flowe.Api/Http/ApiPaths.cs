// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Flowe.Api.Http;

/// <summary>The paths the API serves (requirements §4.3).</summary>
internal static class ApiPaths
{
    public const string Root = "/api";
    public const string Version1 = "/api/v1";
    public const string Hubs = "/hubs";

    /// <summary>Exempt from host filtering and the HTTPS redirect (architecture: Deployment and operations, Running).</summary>
    public const string Health = "/health";
}
