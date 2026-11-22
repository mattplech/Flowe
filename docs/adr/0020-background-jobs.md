# 0020. Background jobs

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §5.3, §5.4, §6.11, §8.8, §8.9, §10.3 · architecture: [Background jobs](../architecture.md#19-background-jobs)

## Context

A background job mechanism must exist from the start (§5.4) for:
- the trash purge;
- cleanup of expired tokens, sessions and links;
- auto-archiving of old completed tasks;
- removal of orphaned files;
- deleting log entries whose retention period has ended (§10.3, ADR 0030).

Jobs act as the System actor (§5.3). There is exactly one app instance, and jobs must be testable without real waiting.

## Decision

- **Jobs are Application use cases** (e.g. `PurgeExpiredTrash`) of the kind `IInternalRequest`, run as `Actor.System("System")`, idempotent and safe to rerun. Only the System actor may run them, and it may run nothing else (ADR 0004).
- **Scheduler:** an in-process `BackgroundService` in Infrastructure runs each registered job on its interval. It uses `PeriodicTimer` constructed with `TimeProvider`, creates a DI scope per run, logs the duration and outcome, and keeps going after failures.
- **Intervals** are configurable (see the job table in the architecture document's [Background jobs](../architecture.md#19-background-jobs) section): hourly for purge, cleanup and auto-archive; daily for orphaned files and log retention. Jobs process in batches, so a long backlog never holds a large transaction.
- **Tests** call the use cases directly with `FakeTimeProvider`; one test covers the scheduler loop itself.

## Alternatives considered

- **Hangfire.** Persistent queues, retries and a dashboard aren't needed for a handful of periodic, idempotent jobs, and it adds storage tables and another UI to secure.
- **Quartz.NET.** Cron scheduling and clustering are more than needed.
- **pg_cron.** Would move business logic into SQL and around the actor, logging and domain events.

## Consequences

- No persistence of job state: a restart simply runs jobs again at the next interval, which is fine because they're idempotent.
- Scaling out (out of scope) would require a distributed lock per job.
