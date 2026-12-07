// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using System.Reflection;

namespace Flowe.Web.Hosting;

/// <summary>
/// Every build runs the app briefly to write the OpenAPI documents (ADR 0016). That run must not
/// connect to a database or start background jobs.
/// </summary>
internal static class OpenApiDocumentGenerator
{
    public static bool IsRunning { get; } = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";

    /// <summary>
    /// Makes the generated documents the same on every machine. The generator sorts the schemas by
    /// name in the current culture, which differs between cultures: in Czech, "ch" sorts after "h",
    /// so <c>TaskChanges</c> would follow <c>TaskDetail</c> there but precede it elsewhere.
    /// </summary>
    public static void UseInvariantCulture()
    {
        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
    }
}
