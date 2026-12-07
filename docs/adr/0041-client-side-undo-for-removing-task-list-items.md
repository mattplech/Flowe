# 0041. Client-side undo for removing task list items

- **Status:** Accepted (2026-12-03)
- **Date:** 2026-12-02
- **Related:** requirements §8.3, §8.11, §9.1, §9.2, §13.5 · architecture: [Soft delete, trash and archive](../architecture.md#11-soft-delete-trash-and-archive), [Frontend](../architecture.md#23-frontend) · ADR 0009, ADR 0014, ADR 0022

## Context

- The task detail dialog removes tags, assignees, checklist items and attachments with one click or tap each (§8.3). On a phone a remove button is easily hit by accident, and a confirmation dialog after every removal makes cleaning up a list tiresome.
- Tasks, columns and tags have a trash and a server-side Undo: the client calls the restore endpoint right after a delete (ADR 0009). The items of a task have no trash. Checklist items and attachments are part of their task, and a tag or assignee link is a row that is simply removed.
- Removing an attachment deletes its file. A server-side undo would have to keep the file until the undo period ends, with a job to clean up afterwards.
- Removals never conflict: items are removed by their identity (§9.1).

## Decision

- **Undo happens before the request.** Removing an item hides it in the client at once and shows a popup with "Undo" and a countdown line. The removal request is sent only when the countdown runs out, 5 seconds; "Undo" cancels the pending request and shows the item again.
- **The countdown pauses** while the popup is hovered or has keyboard focus, so nobody loses the chance to undo while reading it.
- **Several removals:** each has its own popup and pending request. At most three popups are shown; a fourth removal sends the oldest pending request at once.
- **Leaving early:** closing the dialog keeps the popups, which belong to the board. Leaving the page, closing the tab or signing out sends pending removals immediately, with `fetch(..., { keepalive: true })` so the request survives the page being unloaded.
- **Other channels are unaffected:** the REST API and MCP remove immediately; the delay belongs to the web app's UI.
- **Live updates and the cache:** while a removal is pending, the item stays in the TanStack Query cache and is filtered out of what the dialog shows. A live update that changes the item meanwhile doesn't bring it back. If someone else removes it first, the pending removal is dropped when the live update arrives.

## Alternatives considered

- **Confirmation dialogs for every removal.** Safe, but slow when removing several items, especially on a phone; an Undo popup protects just as well with one tap less.
- **Server-side soft delete with an undo endpoint,** as for tasks (ADR 0009). Needs deletion marks on link and checklist rows, a filter on every query, and a cleanup job; attachments would keep their files until the job runs. A few seconds of undo don't justify that.
- **Removing at once and undoing by adding the item again.** Works for tags and assignees, but a re-added checklist item gets a new identity and loses its position unless it is restored exactly, and a removed attachment's file is gone.

## Consequences

- No server changes and no new state: the operations stay plain removals.
- Other users see a removal up to 5 seconds later than they would otherwise (§9.2), and the activity log records it at the time it is sent.
- If the browser crashes or loses the connection before the request is sent, the removal is lost and the item reappears the next time the task is loaded. That is the safe direction to fail in.
- The client needs a small queue of pending removals, kept in the UI-only store (Zustand, ADR 0022), with tests for expiry, undo, pausing and leaving the page.
