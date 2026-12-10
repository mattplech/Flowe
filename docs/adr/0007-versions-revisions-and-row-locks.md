# 0007. Versions, revisions and row locks

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Revised:** 2026-12-03 (examples: a column's done flag no longer exists, since every project has exactly one done column, §8.2; the decision is unchanged) · 2026-12-03 (lock order: a project's last change row becomes the last level, after the task; [ADR 0042](0042-project-last-change-time-in-its-own-row.md) records that decision) · 2026-12-10 (the one-Owner backstop is a partial exclusion constraint checked at commit instead of a partial unique index, because an ownership transfer changes two membership rows in an order EF Core chooses; the decision to keep a constraint as the backstop is unchanged)
- **Related:** requirements §5.4, §7.2, §8.2, §8.3, §9.1, §9.2, §11, §12, §14.5 · architecture: [Concurrency](../architecture.md#9-concurrency), [Ordering algorithm](../architecture.md#10-ordering-algorithm), [Real-time design](../architecture.md#14-real-time-design) · ADR 0008

## Context

Two different concurrency problems have to be solved.

**Users must not silently overwrite each other's work** (§9.1):

- Saving fields that someone else changed since they were loaded must be rejected. This covers every non-list field of tasks, columns, tags and projects, and the text of checklist items, which is edited like a field.
- Moving or reordering a task or column must **never** conflict with field edits (§9.1, §5.4).
- Adding and removing list items (tags, assignees, checklist items, attachments), ticking checklist items and reordering them must never conflict. Items are removed by their identity, so a user can only remove an item they have seen.
- REST and MCP clients may send the version or omit it; without it, the last write wins (§11, §12).

Editing takes minutes, between a stateless load and a save, so this check has to be optimistic.

**Simultaneous requests must not corrupt the server's state.** Each request is correct on its own, but two running at the same moment can combine into a state no rule allows:

- two ownership transfers at once leave a project with two Owners;
- an assignment and a role change to Viewer at once leave a Viewer assigned, which §8.3 forbids;
- a move into a column and the deletion of that column at once put a task on the board inside a deleted column;
- two updates of one task, each incrementing `revision` from the value it loaded, produce the same `revision`, and a client drops the second one as "not newer" (§14.5);
- two moves into the same gap compute the same ordering key.

These requests take milliseconds.

PostgreSQL's `xmin` system column is the usual EF concurrency token, but it changes on *every* update, moves included, so it would create exactly the conflicts §9.1 forbids.

## Decision

**Versions for users:**

- **`version` (int)** on tasks, columns, tags and projects, and on each checklist item. The domain increments it only when a conflict-relevant field changes. A field-edit request may carry `version`; a mismatch returns 409 `concurrency.conflict` with the current state.
- The version travels as a body field, not as ETag/If-Match, so REST and MCP use the same mechanism and the generated TypeScript types include it.

**Revisions for live updates:**

- **`revision` (bigint)** is incremented on every change, including moves, list edits, archive, delete and restore. Live-update payloads and API responses carry it, and clients ignore any state older than what they hold.

**Row locks inside the transaction:**

- **Commands lock the rows they change or rely on** with `SELECT … FOR NO KEY UPDATE`, or `FOR SHARE` for rows they only rely on. Only those rows are locked; the rest of the table stays free, and plain reads are never blocked. `FOR NO KEY UPDATE` still lets other transactions insert rows that refer to the locked row.
- **A fixed lock order** prevents deadlocks: user → project → task counter → column → tag → task, and several rows of one level in ID order. Requests may skip levels but never go back up.
- **What is locked:**
  - membership, role and ownership changes lock the project;
  - creating, renaming, reordering and restoring columns and tags lock the project, because ordering keys, names and count limits are per project;
  - assignments lock the project for share, then the task;
  - creating and unarchiving a task lock the project's task counter row (task numbers and the task limit), then the column and the task;
  - moves, archiving, deleting and restoring lock the affected columns, then the task;
  - column-wide changes (deletion, restore, archive all) lock the column;
  - adding a tag locks the tag for share, then the task;
  - field and list edits lock the task;
  - the project limit and the storage quota lock the user whose limit is checked.
- **Repository methods take the locks** as they load (`GetForMoveAsync`, …). The unit of work records the lowest level locked so far and throws when a request locks out of order, so a wrong order fails tests long before it could deadlock.
- **A lock timeout** of 5 seconds turns a stuck lock into a `server.busy` error.
- **`version` is compared by the domain** on the locked row, not by EF as a concurrency token.
- **Nothing is retried.** Writers to the same rows are serialized, so `revision` can be incremented in memory, and moves into one column can't compute the same ordering key.
- **Constraints stay as the backstop:** unique indexes on ordering keys and names, and an exclusion constraint, checked at commit, allowing one Owner membership per project. Hitting one in a locked path is a bug.

## Alternatives considered

- **`xmin` as the concurrency token.** Moves would conflict with edits, which the requirements forbid.
- **Positions in a separate table** (`task_positions`). Avoids the token problem, but splits one aggregate across tables and complicates the board query and every move.
- **ETag / If-Match.** Allowed by §11 and idiomatic HTTP, but awkward for MCP tools and generated clients. The body field is uniform.
- **Holding locks while a user edits.** Doesn't fit stateless HTTP editing that lasts minutes, and an abandoned edit would block everyone else.
- **`version` as the EF concurrency token, plus retries.** The `UPDATE … WHERE version = …` catches field edits that commit between load and save, and a retry hides it from users. But it doesn't cover state spread over several rows (one Owner per project, an assignee's role), needs a separate retry for ordering-key collisions, and still lets two requests read the same `revision`.
- **`SERIALIZABLE` transactions.** PostgreSQL would detect every one of these anomalies, but by aborting transactions, which then all need retries. Under bursts of moves, many would be aborted and repeated. Explicit locks wait briefly instead.
- **Database-generated revisions** (a sequence). Unique, but they solve only the `revision` problem; the other anomalies remain.
- **Advisory locks** (`pg_advisory_xact_lock`) per project. Simple, but they serialize every write in a project, including edits of unrelated tasks. Row locks serialize only what actually overlaps.

## Consequences

- Users see conflicts only where §9.1 wants them. Concurrent requests can't produce states that the domain rules forbid, without anyone writing a retry.
- The domain decides what counts as a field edit, and unit tests pin it down per field.
- Every command author has to know what to lock. Repository methods make the common cases a single call, and the lock-order check and the concurrency tests catch mistakes.
- Requests that touch the same rows wait for each other for a few milliseconds. Requests that touch different rows don't.
- Two numbers per entity, with clearly separate purposes documented on the entity.
