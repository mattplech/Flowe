# 0027. Audit log visibility and integrity

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §6.4, §6.7, §6.9, §10.2, §10.3 · architecture: [Domain events, activity log and audit log](../architecture.md#12-domain-events-activity-log-and-audit-log) · ADR 0030, ADR 0005

## Context

The audit log (§10.2) records:

- every use of a system permission;
- security events;
- account lifecycle events;
- role and settings changes;
- the emergency command;
- Super Admin access to projects they aren't a member of.

It is append-only and never contains project content. Entries are deleted only when their retention period ends (§10.3, ADR 0030). Accounts are anonymized rather than removed, and audit entries keep the values they recorded (§6.9).

A viewer with `ViewAuditLog` may see only entries whose actor and target user rank at or below the viewer. That leaves open *whose* rank counts: the users' rank **when the entry was written**, or their rank **when the log is viewed**. The difference matters when roles change:

| Situation | Rank when written | Rank when viewed |
|---|---|---|
| A Super Admin is demoted to System Admin | Their Super Admin-era entries stay hidden from System Admins | Their Super Admin-era entries become visible to System Admins |
| A user is promoted to Super Admin | Their earlier entries stay visible to System Admins | Their earlier entries become hidden from System Admins |
| A Super Admin deletes their account | Unaffected | Depends on which rank an anonymized account has |

Rank when viewed would expose a demoted Super Admin's history to System Admins, which is exactly the kind of entry the visibility rule exists to protect (§10.2).

## Decision

### Visibility

- Each entry records `actor_rank` and `target_rank`: the system ranks of the actor and the target user at the moment of the event.
- **A viewer sees an entry** when both recorded ranks are at or below the viewer's own *current* rank.
- **Role changes** record the **higher** of the target's rank before and after the change, so a Super Admin's demotion stays visible only to Super Admins.
- **Project targets** (ManageAllProjects) record the rank of the project's Owner at that moment, because §6.7 counts the Owner as the user acted on.
- **Empty ranks** (no actor, no target user, or the System actor) count as the lowest rank and never hide an entry. A failed sign-in for an unknown username, for example, is visible to every holder of `ViewAuditLog`.
- **Login history** (§6.4) shows a user their own sign-in entries, found by internal ID, and isn't filtered by rank.
- **One writer:** only the audit log writer fills the ranks, from the actor context and the target loaded in the same transaction. The authorization tests cover the visibility of every kind of entry.

### Integrity

- **No edits:** the application has no way to change entries, and a database trigger rejects every `UPDATE`.
- **No deletes except by retention:** the same trigger rejects every `DELETE` of an entry younger than the audit log retention period stored in the settings table (ADR 0030).
- **The app can't bypass the trigger:** requests run as a database role that doesn't own the table, so it can't disable or drop the trigger, has no `UPDATE` or `TRUNCATE` right on the table, and can't change the retention period (ADR 0005). An SQL injection or a bug therefore can't delete recent entries.
- **No foreign keys:** entries survive project deletion and account anonymization unchanged.
- **Contents:** identifiers plus snapshots of username, project key and project name where helpful. Never task titles, descriptions or other project content.
- **What writes entries:**
  - changes, through their domain events, in the same transaction (ADR 0006);
  - read operations that use a system permission, through the authorization step, before the operation runs;
  - each HTTP request and each live-connection join under `AccessProjectContent` (one entry each);
  - reading the audit log itself writes nothing.

## Alternatives considered

- **Rank when viewed.** No extra data, but demoting a Super Admin exposes their history to System Admins.
- **Both ranks must allow it** (recorded *and* current). Hides the most, but also hides a newly promoted user's earlier history from System Admins, which weakens oversight.
- **Recording the rank after a role change** instead of the higher one. A demoted Super Admin's demotion would then be visible to System Admins, although it concerns a Super Admin.
- **The trigger alone, with one database role.** Simpler, but the role that serves requests would own the table and could disable the trigger, so an SQL injection could still erase entries.
- **Database permissions alone, without a trigger** (a runtime role without `DELETE`). The retention job would then need the owner role at runtime, which is the role the app avoids holding while serving requests.

## Consequences

- Visibility never changes after the fact.
- **Demoted admins lose sight of their own past:** a Super Admin demoted to System Admin can no longer see entries from their time as Super Admin, even their own actions. Their login history is unaffected.
- **Promoted users' earlier history stays visible** to lower ranks. Those entries were visible to System Admins when they were written, and this keeps oversight.
- **Recording mistakes can't be corrected**, because the log is append-only. That's why ranks are captured in exactly one place and tested.
- Two small numbers are stored per entry.
- The question of which rank an anonymized account has disappears: every entry carries its own ranks.
