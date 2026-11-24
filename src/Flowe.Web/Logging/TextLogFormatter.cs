// SPDX-License-Identifier: AGPL-3.0-or-later

using Serilog.Events;
using Serilog.Formatting;
using Serilog.Formatting.Display;

namespace Flowe.Web.Logging;

/// <summary>
/// One line per entry, <c>2026-11-24 10:15:03.250Z [WRN]: message</c>: time in UTC, level and
/// message, then the trace ID when the entry has one, so an error report's <c>traceId</c> can
/// still be found in the log (§14.6). An exception follows on the next lines.
/// </summary>
internal sealed class TextLogFormatter(IFormatProvider formatProvider) : ITextFormatter
{
    private readonly MessageTemplateTextFormatter _levelAndMessage = new("[{Level:u3}]: {Message:lj}", formatProvider);

    public void Format(LogEvent logEvent, TextWriter output)
    {
        ArgumentNullException.ThrowIfNull(logEvent);
        ArgumentNullException.ThrowIfNull(output);

        // UTC, like the JSON format, so both read the same on any machine.
        output.Write(logEvent.Timestamp.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss.fff'Z' ", formatProvider));
        _levelAndMessage.Format(logEvent, output);
        if (logEvent.TraceId is { } traceId)
        {
            output.Write(" [trace ");
            output.Write(traceId.ToHexString());
            output.Write(']');
        }

        output.WriteLine();
        if (logEvent.Exception is not null)
        {
            output.WriteLine(logEvent.Exception);
        }
    }
}
