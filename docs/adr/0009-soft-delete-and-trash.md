# 0009. Soft delete and trash

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §5.4, §6.9, §7.1, §8.2, §8.6, §8.8, §8.9, §8.11 · architecture: [Soft delete, trash and archive](../architecture.md#11-soft-delete-trash-and-archive)

## Context

- Soft delete (`DeletedAt`, `DeletedBy`) with global query filters must exist from the first milestone (§5.4).
- The trash (§8.8) has subtle rules:
  - Deleting a column takes its tasks with it.
  - Restoring the column restores only the tasks deleted with it.
  - Tasks deleted on their own show their own deletion info.
  - Visibility depends on permissions.
  - Items are purged after 30 days.
- Name uniqueness interacts with trashed items differently for columns (refuse, offer restore) and tags (recreate means restore) (§8.2, §8.6).
- Until the trash slice exists, deletion is permanent (§8.11).

## Decision

- `deleted_at` and `deleted_by` on tasks, columns and tags. Checklist items and attachments are part of their task and follow it.
- **Deleting a column does not mark its tasks.** A task is visible on the board when its own `deleted_at` and its column's `deleted_at` are both null. Restoring a column therefore restores exactly the tasks deleted with it; tasks deleted earlier keep their own marks and stay in the trash.
- **EF Core 10 named query filters:** a filter named `SoftDelete` on `TaskItem` (own flag and column flag), `Column` and `Tag`. Trash and restore queries opt out explicitly with `IgnoreQueryFilters(["SoftDelete"])`.
- **Deleted tags** keep their `task_tags` rows; the filter hides them, and a restore brings them back (§8.6).
- **Name uniqueness covers trashed rows** (one unique index on `(project_id, lower(name))`). The use cases then implement the two behaviours: columns refuse with `column.name_in_trash`; tags restore the trashed tag and apply the new settings.
- **Purge:** an hourly job permanently deletes items whose `deleted_at` is older than 30 days, cascading to tasks, attachments and files.
- **Archive** is a separate flag (`archived_at`), not a soft delete, and not a global filter. The board and counts exclude it explicitly, because lookups by task key must still find archived tasks.
- **Before the trash slice** (§8.11): deletes are physical, confirmed, and browser-only. The columns and filters exist but stay unused until then.
- **Projects** are deleted physically and immediately (§7.1). **Users** are anonymized (§6.9). Neither uses soft delete.

## Alternatives considered

- **Marking every task when its column is deleted** (e.g. a `deleted_with_column` flag). Explicit, but needs bookkeeping on delete and restore and risks drift. The visibility rule above gets the same behaviour from data that already exists.
- **Moving deleted rows to separate trash tables.** Breaks foreign keys, history references and "return to the previous position".
- **Soft delete before the trash slice.** Deleted names would stay reserved with no way to restore them (§8.2), so §8.11 requires physical deletion until the trash exists.

## Consequences

- Every board query must respect both task and column flags. The named filter makes that the default, and tests cover it.
- The trash query is the one place where the visibility rules of §8.8 are combined with permissions; it gets dedicated integration tests per role.
- Purging is idempotent and safe to rerun.
