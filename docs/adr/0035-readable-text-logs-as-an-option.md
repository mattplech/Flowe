# 0035. Readable text logs as an option

- **Status:** Accepted (2026-11-24)
- **Date:** 2026-11-24
- **Related:** requirements §4.2, §14.6 · architecture: [Deployment and operations](../architecture.md#28-deployment-and-operations) · ADR 0026

## Context

ADR 0026 writes the logs as Serilog's compact JSON on standard output: one object per entry, with the trace ID that errors return to clients as `traceId` (§14.6). That suits log collectors, which read the fields without parsing text.

Many installations have no log collector. Their operators read the logs with `docker compose logs` or `docker logs`, and contributors read them in the console of `dotnet run`. For them, JSON is hard to scan: every line repeats field names, strings are escaped, and a stack trace is one long string with `\n` in it. Piping the output through `jq` or a log viewer helps, but needs a tool installed and a filter remembered.

## Decision

- **A setting chooses the format:** `FLOWE_LOG_FORMAT`, either `json` or `text`. Empty means `json`. Any other value stops the app at startup with an error that names the setting and its two values.
- **`json` stays the default,** so installations that feed a log collector keep working unchanged. Compose passes `json` unless `.env` says otherwise.
- **`text` writes one line per entry:** the time in UTC with milliseconds, the three-letter level in brackets, a colon, and the rendered message, e.g. `2026-11-24 10:15:03.250Z [WRN]: The database isn't available yet. Retrying in 00:00:02.` The brackets and the colon set the level apart from the message, so the eye finds where the message starts. When the entry has a trace ID, it follows as `[trace <id>]`, so a user's error report can still be matched to the log. An exception follows on the next lines, with its stack trace as the runtime prints it.
- **The text format leaves out the other properties** (event ID, source, and the message's values as separate fields). They remain available in the JSON format.
- **Times are in UTC in both formats,** so the same entry reads the same on every machine, whatever the container's or the developer's time zone.
- **Local development uses `text`:** `appsettings.Development.json` sets it, so the console of `dotnet run` is readable. The image doesn't contain that file.
- **No colors.** Docker stores the output, and escape codes would end up in its log files.

## Alternatives considered

- **Only JSON, read through `jq` or a log viewer.** Needs no code, but every operator has to install a tool and keep a filter at hand, and on Windows neither comes with the system.
- **Serilog's default console template** (`[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj}`). Shorter, but without a date or the trace ID, and in local time. Adding `{TraceId}` to a template leaves an empty marker on every entry outside a request.
- **Switching the format by environment** (text in Development, JSON in Production). The image always runs in Production, so operators reading `docker compose logs` would get no benefit.
- **Writing both formats,** JSON to standard output and text to a file. Docker reads only standard output; a file would need a volume and rotation.
- **Colored text** through Serilog's console themes. Pleasant in a terminal, but the codes are stored by Docker and show up as noise in `docker compose logs` piped to a file or `grep`.

## Consequences

- Operators without a log collector set one variable to get readable logs. Those with a collector change nothing.
- A log collector pointed at an installation that uses `text` can't read fields; the `.env.example` comment says which format is for whom.
- Searching text logs for structured values (e.g. all entries of one job) is harder than with JSON; for that, the format can be switched back without losing anything but the earlier entries' fields.
