// SPDX-License-Identifier: AGPL-3.0-or-later

using Serilog;
using Serilog.Events;

namespace Flowe.Web.Logging;

/// <summary>
/// Logs on standard output, each entry with its trace ID: structured JSON, or text when
/// <see cref="LogFormat.Setting"/> asks for it (architecture: Deployment and operations).
/// </summary>
internal static class LoggingExtensions
{
    /// <summary>Verbose, Debug, Information, Warning, Error or Fatal.</summary>
    private const string LevelSetting = "FLOWE_LOG_LEVEL";

    private const string NoEndpoint = "(no endpoint)";

    public static void AddFloweLogging(this WebApplicationBuilder builder)
    {
        var level = builder.Configuration.GetValue(LevelSetting, LogEventLevel.Information);
        var formatter = LogFormat.FormatterFor(builder.Configuration[LogFormat.Setting]);

        // ASP.NET Core's own request lines contain query strings, which must never be logged.
        // The request log below replaces them, so these sources log only problems.
        var frameworkLevel = level > LogEventLevel.Warning ? level : LogEventLevel.Warning;

        builder.Services.AddSerilog(logger => logger
            .MinimumLevel.Is(level)
            .MinimumLevel.Override("Microsoft.AspNetCore", frameworkLevel)
            .MinimumLevel.Override("Microsoft.EntityFrameworkCore", frameworkLevel)
            .Enrich.FromLogContext()
            .WriteTo.Console(formatter));
    }

    /// <summary>
    /// One entry per request with the method, path, status and duration, plus the matched route as
    /// a property: never query strings, bodies or secrets. Paths carry no secrets, because secret
    /// links keep their tokens in the URL fragment, which browsers don't send (ADR 0029). The path
    /// also shows what was asked for when no route matched.
    /// </summary>
    public static void UseFloweRequestLogging(this WebApplication app) =>
        app.UseSerilogRequestLogging(options =>
        {
            options.MessageTemplate = "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0} ms";
            options.GetMessageTemplateProperties = static (context, _, elapsed, statusCode) =>
            [
                new LogEventProperty("RequestMethod", new ScalarValue(context.Request.Method)),
                new LogEventProperty("RequestPath", new ScalarValue(context.Request.Path.Value)),
                new LogEventProperty("RequestRoute", new ScalarValue(RouteOf(context))),
                new LogEventProperty("StatusCode", new ScalarValue(statusCode)),
                new LogEventProperty("Elapsed", new ScalarValue(elapsed)),
            ];
            options.GetLevel = static (context, _, exception) =>
                exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError
                    ? LogEventLevel.Error
                    : IsHealthCheck(context) ? LogEventLevel.Debug : LogEventLevel.Information;
        });

    private static string RouteOf(HttpContext context) =>
        context.GetEndpoint() is RouteEndpoint endpoint ? endpoint.RoutePattern.RawText ?? NoEndpoint : NoEndpoint;

    /// <summary>Compose asks every few seconds; those requests would drown everything else.</summary>
    private static bool IsHealthCheck(HttpContext context) => context.Request.Path == "/health";
}
