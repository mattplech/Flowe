# Flowe API guide

Everything the Flowe web app does is also available through a REST API, for scripts, and an MCP server, for AI agents acting on behalf of a user. This guide explains how to use them: authentication, conventions, errors, limits, and how the API changes over time.

The reference for every endpoint is the OpenAPI document. A running Flowe serves it at `/api/v1/openapi.json` to signed-in users, and the repository keeps it in [web/openapi/flowe-v1.json](../web/openapi/flowe-v1.json).

> **Status.** Flowe is in development. The API so far covers first-run setup and signing in, projects and their settings, boards, columns, tasks, tags, members and personal settings such as favorites and sort modes, which the web app uses. Personal access tokens for scripts and the MCP server arrive in later releases; this guide grows with them.

## Contents

1. [Authentication](#authentication)
2. [Conventions](#conventions)
3. [Errors](#errors)
4. [Rate limits and a busy server](#rate-limits-and-a-busy-server)
5. [Versions and deprecations](#versions-and-deprecations)

## Authentication

| Credential | Who uses it | How it is sent |
|---|---|---|
| Session cookie | The web app | Set by signing in; sent by the browser |
| REST API token `flowe_api_…` | Scripts | `Authorization: Bearer …` — *not available yet* |
| MCP token `flowe_mcp_…`, or OAuth | AI agents, at `/mcp` | `Authorization: Bearer …` — *not available yet* |

Requests that change something (`POST`, `PUT`, `PATCH`, `DELETE`) with the session cookie must also:

- come from Flowe's own pages: the `Origin` header must be Flowe's address, or, where a browser leaves it out, `Sec-Fetch-Site` must be `same-origin`;
- carry the session's CSRF token in the `X-CSRF-Token` header. `GET /api/v1/session` returns it.

Requests with a bearer token need neither, because another website can't make a browser send one.

## Conventions

- **Paths** start with the API version: `/api/v1/…`. They are lower case, with words joined by hyphens.
- **JSON** uses camelCase field names and strings for enumerations. Numbers are always JSON numbers, never strings.
- **Unknown fields and values:** a version only ever *adds* endpoints, optional fields and enumeration values (see [Versions and deprecations](#versions-and-deprecations)). Ignore fields you don't know, and handle enumeration values you don't know.
- **Identifiers:** every object has an `id`, a UUID that never changes. Projects and tasks also have a `key` that people use, such as `WEB` and `WEB-42`; wherever a path names a project or a task, either form works.
- **Times** are ISO 8601, in the signed-in user's time zone, with its offset. The zone is the user's Regional setting, which `PATCH /api/v1/me/preferences` changes with `timeZone`.
- **Responses are never cached:** every API response carries `Cache-Control: no-store`, except files: an avatar, `GET /api/v1/files/{id}`, never changes behind its address and may be cached for good.
- **Uploads** are multipart forms. An avatar is `PUT /api/v1/me/avatar` with the image as `file` (JPEG, PNG or WebP, 5 MB by default) and the square it shows as `cropX`, `cropY` and `cropSize`, in the image's pixels.
- **Text** is trimmed and normalized to Unicode NFC. Each field's limits are in the OpenAPI document (`minLength`, `maxLength`); lengths count Unicode characters, not bytes.

## Errors

Every error is a [Problem Details](https://www.rfc-editor.org/rfc/rfc9457) response, with the content type `application/problem+json`:

```json
{
  "type": "urn:flowe:error:validation.failed",
  "title": "One or more fields are invalid.",
  "status": 400,
  "code": "validation.failed",
  "errors": {
    "username": [{ "code": "too_short", "message": "At least 3 characters." }]
  },
  "traceId": "00-4bf92f3577b34da6a3ce929d0e0e4736-00f067aa0ba902b7-01"
}
```

- **Decide by `code`,** never by `title` or `message`: codes never change once released, while the text may be reworded. The OpenAPI document lists every code, as the values of `code`.
- **`errors`** lists every invalid field at once, by the field's name in the request, each with a code such as `required`, `too_short`, `too_long` or `invalid_characters`.
- **`traceId`** is written to Flowe's log too. Quote it when you report a problem.

| Status | Meaning | Examples |
|---|---|---|
| 400 | The request is invalid; nothing changed | `validation.failed`, `request.malformed` |
| 401 | Not signed in, or the credentials are wrong | `auth.unauthenticated`, `auth.sign_in_failed` |
| 403 | Signed in, but not allowed this way | `access.forbidden` (your project role or system role lacks the permission), `member.rank_not_allowed` (the rank rules: you can only change people ranked below you, and give roles ranked below your own), `access.channel_not_allowed`, `auth.reauthentication_required`, `csrf.token_invalid`, `csrf.cross_origin` |
| 404 | It doesn't exist, or you can't see it | `project.not_found`, `column.not_found`, `task.not_found`, `tag.not_found`, `project_tag.not_found`, `invite.not_found`, `invitation.not_found`, `member.not_found`, `user.not_found` |
| 409 | The request conflicts with the current state | `concurrency.conflict`, `column.name_taken`, `column.name_in_trash`, `tag.name_taken`, `tag.name_in_trash`, `task.column_in_trash`, `project_tag.name_taken`, `project.task_limit_reached`, `task.tag_limit_reached`, `invite.already_used`, `member.already_member`, `invitation.already_pending`, `member.owner_cannot_leave`, `task.assignee_not_assignable`, `setup.required` |
| 429 | Too many requests; see below | `rate_limit.exceeded` |
| 500 | A fault on the server; the response contains no details | `server.error` |
| 503 | The server is busy; see below | `server.busy` |

**Confirming your identity.** A few browser-only actions, such as creating an invite link, transferring a project's ownership and deleting a project, need you to have entered your password within the last 15 minutes; signing in counts. Otherwise they answer 403 `auth.reauthentication_required`: send the password to `POST /api/v1/session/reauthenticate` and repeat the request. The web app does this for you with its "Confirm it's you" dialog.

A project you can't see answers 404, like one that doesn't exist, so the API never reveals which projects exist. A task path such as `/api/v1/tasks/WEB-42` names its project too: if you can't see the project, or no project has the task's ID, the answer is `project.not_found`; `task.not_found` means the project is yours to see but has no such task.

**Edits and conflicts.** A response contains each object's `version`. Send it back with an edit, such as renaming a column, and the edit is refused with 409 `concurrency.conflict` if someone else changed the object since; the response's `current` field holds the object as it is now, so you can compare and try again. Without `version`, the last edit wins. Moves never conflict.

**Moves.** Tasks and columns are moved by naming their new neighbours, never an index: `POST /api/v1/tasks/{task}/move` with `{ "columnId": …, "after": …, "before": … }` puts a task right after the task `after` if that task is in the column, otherwise right before `before` if it is, otherwise at the bottom of the column. The column may be the task's own. A neighbour that has moved away meanwhile is simply ignored, so a move never fails because someone else moved a card. Moving a task into the done column sets its `completedAt`, and moving it out clears it. Columns move the same way, with `POST /api/v1/projects/{project}/columns/{columnId}/move`.

**Tags.** A project has two kinds. Its tags label its tasks: `GET`, `POST /api/v1/projects/{project}/tags` lists and creates them, `PATCH` and `DELETE /api/v1/projects/{project}/tags/{tagId}` renames or recolors and deletes one, and `PUT` and `DELETE /api/v1/tasks/{task}/tags/{tagId}` adds one to a task and removes it; adding a tag twice, or removing one the task doesn't have, changes nothing. The board lists the `tags`, and each task summary names its tags by ID, in the order they were added; a new task may be created with `tags` too. Project tags label the project itself: they come with project summaries and details as `tags`, may be given when creating a project, and are changed with `POST /api/v1/projects/{project}/project-tags` and `PATCH` and `DELETE /api/v1/projects/{project}/project-tags/{tagId}`. Names are unique within the project regardless of letter case. Deleting a tag moves it to the trash (see below); deleting a project tag is always permanent.

**The trash.** Deleting a task, a column (with its tasks) or a tag moves it to the project's trash for 30 days, after which it is deleted permanently. `GET /api/v1/projects/{project}/trash` lists what you may see there: tasks with the DeleteTask permission, columns with every task in them with ManageColumns, and tags with ManageTags; each item says who deleted it, `at` and `purgeAt`. `POST /api/v1/tasks/{task}/restore`, `POST /api/v1/projects/{project}/columns/{columnId}/restore` and `POST /api/v1/projects/{project}/tags/{tagId}/restore` bring an item back to its place; restoring something that isn't in the trash changes nothing. A restored column brings back the tasks deleted with it, but not tasks deleted on their own before it. A task whose column is in the trash too answers 409 `task.column_in_trash` unless you restore the column first or send `{ "columnId": … }`, which puts it at the bottom of that column. Names in the trash stay taken: renaming a column or tag to one answers 409 `column.name_in_trash` or `tag.name_in_trash`, whose `current` holds the item's `id` and `name`, so you can restore it instead; creating a tag with such a name restores that tag with your color. Deleting permanently, `DELETE /api/v1/tasks/{task}/trash`, `…/columns/{columnId}/trash`, `…/tags/{tagId}/trash` and `DELETE /api/v1/projects/{project}/trash` for everything you see there, is available in the browser only.

**Personal settings.** Some settings are yours alone and change nothing for other members. `PUT` and `DELETE /api/v1/projects/{project}/favorite` star and unstar a project; project summaries say whether it is a `favorite`. `PUT /api/v1/projects/{project}/columns/{columnId}/sort-mode` with `{ "mode": "dueDate" }` sets how you see a column's tasks; the board lists your `sortModes` by column ID, leaving out columns in the manual order (`"manual"`). The board still returns tasks in manual order, so a client that shows them sorted sorts them itself, falling back to the manual order on ties; a task moved into a sorted column is best sent without neighbours, which puts it at the bottom of the manual order. `POST /api/v1/projects/{project}/opened` records that you opened a project, which project summaries give as `lastOpenedAt`; the web app's recent projects come from it.

**Partial updates.** `PATCH` changes only the fields you send. A field that may be empty is cleared with `null`, such as a task's `dueAt`; for fields that can't be cleared, such as a task's `title`, `null` is the same as leaving the field out.

## Rate limits and a busy server

- **429 `rate_limit.exceeded`:** you sent more requests than allowed. Opening a board has a limit of its own, 60 a minute by default, and so have checking project keys, 30 checks a minute and 300 a day, creating invite links, 20 an hour, uploads, 30 a minute, and searching for people to invite, 60 a minute. Wait the number of seconds in the `Retry-After` header, then try again. Limits count per user across the web app, the REST API and MCP together, so switching channels doesn't reset them. Requests that need no sign-in, such as signing in, are limited per IP address.
- **503 `server.busy`:** the server is doing as much expensive work as it allows at once, for example checking passwords or processing images. Wait the number of seconds in `Retry-After`, then try again.

Every limit is set by the operator of the Flowe installation; the defaults are in [.env.example](../.env.example). Normal work, such as changing 20 tasks in a row, stays well within them.

## Versions and deprecations

This section is the one place where Flowe's API versioning policy and current deprecations are defined. The changelog, the OpenAPI documents and the API's response headers point here.

- **The version is part of the path:** `/api/v1/…`. It is independent of Flowe's release numbers and changes only when the API breaks compatibility.
- **Within a version, changes are only additive:** new endpoints, new optional fields, new enumeration values. Existing behavior doesn't change.
- **A breaking change creates a new version,** such as `/api/v2/…`. Both versions then work side by side. Only the endpoints the web app's sign-in uses (`/api/v1/auth/…` and `/api/v1/session`) are exempt: they serve the web app alone, which is always deployed together with the server.
- **The old version is deprecated** when the new one is released. A deprecation is announced in:
  - the table below;
  - the changelog, under "Deprecated";
  - the old version's OpenAPI document, where its operations are marked `deprecated`;
  - every response of the old version, through the `Deprecation` and `Sunset` headers.
- **A deprecated version keeps working for at least 6 months** after the announcement. Then it is removed.

### Current deprecations

| Version | Deprecated since | Removed no earlier than | Replaced by |
|---|---|---|---|
| — | — | — | — |

There are none: `v1` is the current and only version.
