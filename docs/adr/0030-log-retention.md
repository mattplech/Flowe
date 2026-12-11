# 0030. Log retention

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-21
- **Revised:** 2026-12-11 (correction: the instructions for operators moved from the README to [docs/self-hosting.md](../self-hosting.md); the warning about shortening a retention period belongs there)
- **Related:** requirements §4.2, §6.4, §6.7, §6.9, §10.1, §10.2, §10.3 · architecture: [Persistence](../architecture.md#8-persistence), [Domain events, activity log and audit log](../architecture.md#12-domain-events-activity-log-and-audit-log), [Background jobs](../architecture.md#19-background-jobs), [Resource estimates](../architecture.md#29-resource-estimates) · ADR 0005, ADR 0027

## Context

Without retention, both logs grow forever.

- **The activity log** grows with every change: about 0.5 KB per change. A busy instance with agents (20,000 changes a day) adds 3–4 GB a year. A small team adds about 100 MB a year.
- **The audit log** is much smaller: mostly sign-ins and admin actions. An internet-facing instance under constant password guessing grows it too.

The requirements (§10.3) give both logs a retention period, set in the server configuration, which no user can change in the app:

- **Audit log:** 180 days by default, the same period GitHub uses for its audit log.
- **Activity log:** 365 days by default. The activity log is also each task's history (§10.1), and long-lived tasks such as backlog items would lose most of it with a shorter period such as 90 days. A year is also the default of comparable activity feeds, such as Nextcloud's.
- **Either** can be set to keep entries forever.

Two problems come with deletion:

- The audit log is append-only (ADR 0027), so deleting must be possible without opening a way to delete recent entries.
- Shortening the retention period deletes entries. Someone could use that to erase the record of what they did.

## Decision

- **Settings:** the environment variables `FLOWE_AUDIT_LOG_RETENTION_DAYS` and `FLOWE_ACTIVITY_LOG_RETENTION_DAYS`. Each holds a number of days from 30 to 3,650, or `forever`. The defaults are 180 and 365. An invalid value stops the app at startup with a clear error.
- **Who may change them:** only the server's operator, by changing the configuration and restarting. There is no system permission for retention and no setting in the admin area.
- **Startup:** the app copies both periods into `SystemSettings` (`AuditLogRetentionDays`, `ActivityLogRetentionDays`; empty means "keep forever"), through the owner database role, where the audit log trigger reads them. When a period differs from the stored one:
  - the change is audited with the actor "System", with the old and new period;
  - when a period becomes shorter, the application log states how many entries the next cleanup will delete.
- **Cleanup:** a daily job deletes expired entries:
  - in batches of 5,000 rows, each batch in its own short transaction;
  - using the existing `occurred_at` indexes;
  - writing the counts to the application log, not the audit log, so the cleanup doesn't fill the log it cleans.
- **Protection in the database:**
  - The audit log trigger accepts a `DELETE` only for rows older than the retention period currently stored in `system_settings`, and nothing can update any entry.
  - The runtime database role can't change the retention columns, disable the trigger or truncate the table (ADR 0005). A bug or SQL injection in the app therefore can't delete recent entries.
  - A check constraint enforces the 30-day minimum.
- **Saying so in the UI:** task history, the activity log and the audit log viewer state the current retention period, so a short history isn't mistaken for missing data.
- **Fields on the task** — created at and by, updated at, completed at — don't depend on the activity log and are never deleted by retention.

## Alternatives considered

- **Keeping both logs forever.** The simplest, but the activity log grows without limit.
- **Monthly partitions, dropping old ones.** The fastest way to delete large volumes. But EF Core has no partitioning support, so migrations would need raw SQL. Managing partitions would be another job, and retention would be rounded to whole months. Batch deletes are enough at this scale. Partitioning can replace them later without changing the settings.
- **Retention under `ManageSettings`**, which System Admins also hold. A System Admin could then shorten the audit log retention and erase older entries, including entries about their own actions.
- **A Super Admin-only system permission**, changed in the admin area with a confirmation dialog. One stolen Super Admin session could still shorten the audit log and erase older entries. Retention is a decision about the installation, not about its users, so it belongs to the operator, who already controls the server and the database.
- **Activity log retention per project, set by Owners.** More flexible, but the requirements call for one system-wide policy that users can't change (§10.3).
- **Exporting old entries to files before deleting them.** Adds file formats and storage management. Operators who need long-term records can choose "keep forever".

## Consequences

- **Storage is bounded.** At the busy-instance figure, a year of activity is about 3.5 GB; a small team's levels off at about 90 MB.
- **Old task history is lost.** A task older than the activity log retention period shows only its recent history. Who moved it to a done column more than a year ago is no longer known, although "Completed at" still is.
- **Investigations have a deadline.** An incident must be investigated within the audit log retention period.
- **No user can shorten the logs.** Only the operator can, to a minimum of 30 days. The change is audited and stays visible until it expires too.
- **No confirmation dialog.** A shorter period takes effect at the next daily cleanup after a restart. The application log states how many entries will be deleted, and [docs/self-hosting.md](../self-hosting.md) warns operators that shortening a period permanently deletes the older entries.
- **Disk space is reused, not returned.** PostgreSQL reuses the space of deleted rows, so the database levels off rather than shrinking.
