// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics;
using System.Globalization;
using System.Net;
using System.Text.Json;
using Flowe.Integration.Tests.TestHost;
using Flowe.Web.Logging;
using Serilog.Events;
using Serilog.Parsing;

namespace Flowe.Integration.Tests.Hosting;

/// <summary>Logs are JSON by default, or readable text when <c>FLOWE_LOG_FORMAT</c> asks for it (ADR 0035).</summary>
public sealed class LogFormatTests(PostgresServer postgres)
{
    private static readonly DateTimeOffset Time = new(2026, 11, 24, 10, 15, 3, 250, TimeSpan.Zero);

    private static readonly ActivityTraceId TraceId = ActivityTraceId.CreateFromString("4bf92f3577b34da6a3ce929d0e0e4736");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("json")]
    [InlineData("JSON")]
    public void Json_is_the_default_and_writes_one_object_per_entry(string? setting)
    {
        var output = Format(setting, Entry(LogEventLevel.Warning, traceId: TraceId));

        using var entry = JsonDocument.Parse(output);
        entry.RootElement.GetProperty("@m").GetString().ShouldBe("Job \"cleanup\" took 12 ms");
        entry.RootElement.GetProperty("@l").GetString().ShouldBe("Warning");
        entry.RootElement.GetProperty("@tr").GetString().ShouldBe(TraceId.ToHexString());
    }

    [Fact]
    public void Text_writes_one_line_with_time_level_message_and_trace_id()
    {
        var output = Format("text", Entry(LogEventLevel.Warning, traceId: TraceId));

        output.ShouldBe($"2026-11-24 10:15:03.250Z [WRN]: Job cleanup took 12 ms [trace {TraceId.ToHexString()}]{Environment.NewLine}");
    }

    [Fact]
    public void Text_leaves_out_the_trace_id_when_an_entry_has_none()
    {
        var output = Format("text", Entry(LogEventLevel.Information));

        output.ShouldBe($"2026-11-24 10:15:03.250Z [INF]: Job cleanup took 12 ms{Environment.NewLine}");
    }

    [Fact]
    public void Text_writes_an_exception_on_the_lines_after_the_entry()
    {
        var exception = new InvalidOperationException("The job failed.");

        var output = Format("text", Entry(LogEventLevel.Error, exception));

        output.ShouldBe($"2026-11-24 10:15:03.250Z [ERR]: Job cleanup took 12 ms{Environment.NewLine}{exception}{Environment.NewLine}");
    }

    [Fact]
    public void The_app_refuses_to_start_with_an_unknown_format()
    {
        using var app = new FloweAppFactory(new Dictionary<string, string> { [LogFormat.Setting] = "pretty" });

        var exception = Should.Throw<InvalidOperationException>(app.StartServer);

        exception.Message.ShouldContain("FLOWE_LOG_FORMAT must be 'json' or 'text', but is 'pretty'.");
    }

    [Fact]
    public async Task The_app_runs_with_the_text_format()
    {
        var settings = new Dictionary<string, string>(postgres.SettingsFor(await postgres.CreateDatabaseAsync()))
        {
            [LogFormat.Setting] = LogFormat.Text,
        };
        await using var app = new FloweAppFactory(settings);
        using var client = app.CreateClient();

        using var response = await client.GetAsync(new Uri("/health", UriKind.Relative), TestContext.Current.CancellationToken);

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private static string Format(string? setting, LogEvent entry)
    {
        using var output = new StringWriter(CultureInfo.InvariantCulture);
        LogFormat.FormatterFor(setting).Format(entry, output);
        return output.ToString();
    }

    private static LogEvent Entry(LogEventLevel level, Exception? exception = null, ActivityTraceId? traceId = null) =>
        new(
            Time,
            level,
            exception,
            new MessageTemplateParser().Parse("Job {Job} took {Elapsed} ms"),
            [new LogEventProperty("Job", new ScalarValue("cleanup")), new LogEventProperty("Elapsed", new ScalarValue(12))],
            traceId ?? default,
            default);
}
