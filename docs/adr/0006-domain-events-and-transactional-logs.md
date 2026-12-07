# 0006. Domain events and transactional logs

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Revised:** 2026-12-03 (examples: a column's done flag no longer exists, since every project has exactly one done column, §8.2; the decision is unchanged)
- **Related:** requirements §5.4, §9.2, §10.1, §10.2 · architecture: [Domain model](../architecture.md#7-domain-model), [Domain events, activity log and audit log](../architecture.md#12-domain-events-activity-log-and-audit-log)

## Context

§5.4 requires domain events from the start, consumed by the activity log, the audit log and live updates.

- **Logs must not be lost.** If log entries were written after the commit, a crash or failure between the two would lose them. The audit log is a security record (§10.2), and the activity log must record every change (§10.1).
- **Live updates must only be sent for changes that were actually committed.**
- **Some changes affect many tasks at once:** "Archive all", the auto-archive job, removing a member's assignments. One event and one log write per task would mean up to 5,000 of each.
- **Descriptions can be long** (up to 50,000 characters), and recording both versions of every edit would make descriptions the bulk of the activity log (§10.1).

## Decision

1. Aggregates record domain events that carry everything consumers need, including old and new values.
2. `IUnitOfWork.CommitAsync` collects events from tracked aggregates and runs **in-transaction handlers** (`IInTransactionEventHandler<T>`): the activity log writer and the audit log writer. They add their rows to the same unit of work.
3. The changes and the log rows are saved and committed **in one transaction**. If a log write fails, the whole change fails.
4. **After-commit handlers** (`IAfterCommitEventHandler<T>`) then run: today only the live-update dispatcher. Their failures are logged and never fail the request.
5. **Bulk changes raise one event** that lists the affected tasks. The activity log writer turns it into one entry per task with a single `INSERT … SELECT`, so each task's history stays complete; the dispatcher sends one message.
6. **Descriptions are logged as "changed"** without their text. The event still carries the values, so another consumer could use them; the activity log writer leaves them out.
7. **Audit entries for read operations** that use a system permission are written by the authorization decorator, because queries don't raise domain events. They are written before the query runs, in their own short transaction, so a query that fails is still recorded.

## Alternatives considered

- **Everything after commit.** Simpler, but log entries can be lost.
- **A transactional outbox** (events stored in the transaction, dispatched by a background worker). The robust choice when side effects reach external systems. Here the only after-commit consumer is SignalR within the same process, and clients already reload on reconnect, so an outbox would add latency and moving parts without real benefit. It remains an option if external consumers ever appear.
- **One event per task in bulk changes.** Uniform, but thousands of events, log inserts and live messages for one click.
- **Storing descriptions as diffs.** Smaller than full copies, but a diff format to design, store and render, for a history that retention deletes after a year anyway.

## Consequences

- The data and its activity and audit logs can never diverge.
- Live updates are best-effort; missed messages are covered by the reload on reconnect (§9.2).
- Event handlers within the transaction must be fast and must not call external services.
- Task history doesn't show what a description said before an edit. Deleted description text doesn't linger in the log.
