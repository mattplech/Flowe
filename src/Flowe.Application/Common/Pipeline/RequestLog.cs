// SPDX-License-Identifier: AGPL-3.0-or-later

using Flowe.Application.Common.Results;
using Microsoft.Extensions.Logging;

namespace Flowe.Application.Common.Pipeline;

/// <summary>One line per operation: its name, outcome and duration. Never payloads or secrets.</summary>
internal static partial class RequestLog
{
    private const string Category = "Flowe.Requests";

    public static ILogger CreateLogger(ILoggerFactory loggerFactory) => loggerFactory.CreateLogger(Category);

    public static void Completed<T>(ILogger logger, Type request, Result<T> result, TimeSpan elapsed)
    {
        if (logger.IsEnabled(LogLevel.Information))
        {
            LogCompleted(logger, request.Name, result.IsSuccess ? "succeeded" : result.Error.Code, elapsed.TotalMilliseconds);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "{Request} {Outcome} in {Elapsed:0.0} ms", SkipEnabledCheck = true)]
    private static partial void LogCompleted(ILogger logger, string request, string outcome, double elapsed);
}
