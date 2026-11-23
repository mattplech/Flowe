// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Reflection;

namespace Flowe.Web.Hosting;

/// <summary>
/// Every build runs the app briefly to write the OpenAPI documents (ADR 0016). That run must not
/// connect to a database or start background jobs.
/// </summary>
internal static class OpenApiDocumentGenerator
{
    public static bool IsRunning { get; } = Assembly.GetEntryAssembly()?.GetName().Name == "GetDocument.Insider";
}
