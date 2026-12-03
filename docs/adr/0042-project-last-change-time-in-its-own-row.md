# 0042. A project's last change time in a row of its own

- **Status:** Accepted (2026-12-03)
- **Date:** 2026-12-03
- **Related:** requirements §7.1, §10.1, §10.3, §13.8 · architecture: [Domain model](../architecture.md#7-domain-model), [Concurrency](../architecture.md#9-concurrency), [Domain events, activity log and audit log](../architecture.md#12-domain-events-activity-log-and-audit-log) · ADR 0006, ADR 0007, ADR 0030

## Context

- The project card on the home page shows when anything in the project last changed, and its default sort, "Last edited", orders projects by that time (§13.8). The project details show it too (§7.1).
- "Anything" covers tasks, columns, tags, members and invitations, and the project's own fields, including deletions and moves within a column, which change no `updated_at`.
- Every change in a project already writes an activity log entry in the same transaction (§10.1, ADR 0006). The activity log therefore knows the answer, but retention removes old entries (§10.3, ADR 0030).
- Task edits lock only the task row, and moves only the columns and the task (ADR 0007). Writes to different tasks of one project run in parallel, and should keep doing so.

## Decision

- **A table of its own:** `project_last_changes`, one row per project with `project_id` (primary key, deleted with the project) and `changed_at`. The row is inserted together with the project, with the creation time.
- **Set where the activity log is written.** Whenever the activity log writer adds entries for a project, it also sets that project's `changed_at` to the time of the change, as the last statement before the commit. Every change recorded in the activity log, bulk changes included, thus moves the time, and nothing else does: personal settings such as favorites and sort modes aren't changes in the project.
- **Never backwards:** the statement sets `changed_at = GREATEST(changed_at, @time)`, so a transaction that waited for the row can't move the time back.
- **The last level of the lock order:** the `UPDATE` locks the row until the commit. It comes after every other lock of the transaction, so the order becomes user → project → task counter → column → tag → task → last change. A transaction touches one project, so it takes at most one such row.
- **Reading:** the home page, its sort and the project details join the row; the "Last edited" sort uses an index on `changed_at`.

## Alternatives considered

- **A column on the project row.** Every task edit would lock the project row at its end, below the task in time but above it in the lock order, which risks deadlocks with membership changes; and every write would wait for every long project-level operation.
- **The newest activity log entry.** Needs no new state, but once retention has removed a quiet project's entries, the time falls back to nothing, or to the creation time, and the order of the home page changes for no visible reason.
- **The newest `updated_at` of the project's tasks, columns and the project.** Misses deletions, moves within a column and membership changes, and costs a scan of every task per project on each home page load.
- **The task counter row.** It is locked early, by task creation, so updating it at the end of other transactions would break the lock order; and it would make every change wait for task creation.

## Consequences

- One extra `UPDATE` per change in a project. Commits within one project wait for each other for the moment between that `UPDATE` and the commit; changes in different projects never do.
- The last change time and the activity log can't disagree, because both are written by the same handler in the same transaction.
- The lock-order check doesn't see this lock, since it isn't taken through a locking query. Integration tests check that concurrent changes in one project neither deadlock nor move the time backwards.
