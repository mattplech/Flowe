// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Globalization;
using Serilog.Formatting;
using Serilog.Formatting.Compact;

namespace Flowe.Web.Logging;

/// <summary>
/// How log entries are written to standard output (ADR 0035): JSON for log collectors, by default,
/// or one line of text per entry for people reading <c>docker compose logs</c>.
/// </summary>
internal static class LogFormat
{
    public const string Setting = "FLOWE_LOG_FORMAT";

    public const string Json = "json";

    public const string Text = "text";

    public const string Default = Json;

    /// <summary>The formatter for the setting's value; empty means the default.</summary>
    public static ITextFormatter FormatterFor(string? value) => value?.Trim().ToLowerInvariant() switch
    {
        null or "" or Json => new RenderedCompactJsonFormatter(),
        Text => new TextLogFormatter(CultureInfo.InvariantCulture),
        _ => throw new InvalidOperationException(
            $"{Setting} must be '{Json}' or '{Text}', but is '{value}'."),
    };
}
