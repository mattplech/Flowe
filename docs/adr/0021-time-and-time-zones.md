# 0021. Time and time zones

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §5.4, §8.3, §13.3, §14.4 · architecture: [Time and time zones](../architecture.md#21-time-and-time-zones)

## Context

- No code may read the system clock directly (§5.4).
- Timestamps are stored in UTC and shown in the user's time zone. REST and MCP return ISO 8601 with the offset of the user's zone, and read input without an offset in that zone (§14.4).
- Due dates have a date and a time, and the picker preselects 23:59 local time.
- The user's zone is stored on the server, initially the browser's zone at registration (§13.3).
- Live-update messages go to a whole group of users at once (§9.2), who may be in different zones.

## Decision

- **Clock:** `TimeProvider` is injected everywhere. `BannedSymbols.txt` (BannedApiAnalyzers) bans `DateTime.Now`, `DateTime.UtcNow`, `DateTime.Today`, `DateTimeOffset.Now` and `DateTimeOffset.UtcNow`, and warnings are errors. Tests use `FakeTimeProvider`.
- **Storage:** `timestamptz`, UTC `DateTimeOffset` in code.
- **Zones:** IANA IDs, resolved with `TimeZoneInfo`. The runtime image includes tzdata (`-chiseled-extra`, ADR 0026).
- **Application works in UTC:** DTOs carry UTC values, so one DTO can be sent to anyone, live-update messages included.
- **Output:** `Flowe.Api` (a JSON converter) and `Flowe.Mcp` (the result formatter) convert timestamps to the user's zone, taken from the actor, when they write the response.
- **Input** without an offset is read in the user's zone by the same adapters, before the request reaches Application. In a DST gap the time moves forward to the first valid instant; an ambiguous time uses the earlier offset. Both rules are unit-tested.
- **Frontend:** displays times in the user's **stored** zone, not the browser's, using `@internationalized/date` and `Intl.DateTimeFormat` with the user's date format, 12/24-hour preference and first day of the week.

## Alternatives considered

- **NodaTime** (with the Npgsql plugin). More precise types (`Instant`, `ZonedDateTime`), but a dependency that spreads through every layer. The BCL types plus clear conversion rules are enough here.
- **Storing due dates as local date-times plus a zone.** Makes "overdue" depend on the zone and complicates queries. The spec defines overdue by instant.
- **Displaying in the browser's zone.** Contradicts the stored setting (§13.3) and confuses users who travel.
- **Converting in the Application layer.** REST and MCP would behave identically without any adapter code, but DTOs would be tied to one user's zone, which breaks for live-update messages sent to a whole group.

## Consequences

- Both adapters must convert. They share one conversion helper in Application, so the rules for gaps and overlaps exist once, and contract tests check that no response contains a UTC time where the user's zone is expected.
- Background jobs work in UTC only; they have no user zone.
