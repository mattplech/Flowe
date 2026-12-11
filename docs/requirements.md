# Flowe — Requirements

This document describes **what** Flowe does and the constraints it is built under. It is written for everyone who works on or with Flowe: contributors, reviewers, people evaluating or operating it, and coding agents.

## How to read this document

- **What, not how.** The design — structure, libraries, algorithms — is described in [architecture.md](architecture.md), and the reasons behind each decision in the [ADRs](adr/README.md).
- **Priorities:** every requirement is **must-have** unless it's marked **[Should]** or **[Nice]**. §15 summarizes the priorities.
- **References:** `§` + number points to a section of this document, e.g. §8.4 for "Ordering and sorting". The architecture document and the ADRs use the same notation.
- **Kept current:** when a requirement changes, or a gap or contradiction is found, this document is updated first (§2.2).
- **Coding agents** working on the repository follow [AGENTS.md](../AGENTS.md) as well.

---

## 1. Overview

Flowe is a self-hosted kanban app for team task management.

- A **project** contains any number of **columns**; a column contains any number of **tasks**.
- Several users work on a project at the same time and see each other's changes live.
- Access is controlled by **project roles** (Owner, Admin, Member, Viewer) and app-wide **system roles** (Super Admin, System Admin).
- Everything the web app can do is also available through a **REST API** (for automation) and an **MCP server** (for AI agents acting on behalf of a user), with a few deliberate restrictions (§6.10).
- Flowe runs on a single server as one Docker container plus PostgreSQL.

### 1.1 Goals, in order of priority

1. **Code quality and architecture.** Flowe is meant to show what a clean, well-tested codebase looks like. Clear structure and boundaries, readable code and thorough tests matter more than the number of features or development speed.
2. **Always working, demonstrable early.** The app runs and can be demonstrated after every increment (§16).
3. **The complete feature set** described in this document.

---

## 2. Development process

### 2.1 Architecture first

The design is documented before production code is written:

- `docs/architecture.md`: solution and project structure, layer responsibilities, chosen libraries with reasons, authentication design (cookies, tokens, OAuth), real-time design, ordering algorithm, soft delete, file storage, background jobs, testing strategy, CI and frontend structure.
- `docs/adr/`: one Architecture Decision Record per significant decision (`0001-<title>.md`, `0002-<title>.md`, …).

Production code starts once the architecture has been reviewed and accepted. Later design changes update both in the same change.

### 2.2 Changing requirements and design

- Requirements are recorded in this document, design decisions in ADRs. A change to either is written down no later than the change that implements it.
- Gaps and contradictions in the requirements are resolved and recorded here, never filled with assumptions in code.
- A feature this document doesn't describe is added here, and agreed in review, before it is built.

### 2.3 Vertical slices

- Every increment delivers one feature through all layers: database migration, domain and application logic, API, UI and tests. Example: a "tags" slice contains the migration for the tags table, the tag entity and its rules, the create-tag use case with its permission check, the REST endpoint, the regenerated TypeScript client, the tag UI on the board, and the tests.
- Layers are never built for many features at once (all tables, then the whole API, then all screens). Foundational work without UI, such as the skeleton (§16.3), is fine.
- After every increment, `docker compose up` on a clean machine starts a working app that anyone can try out.

### 2.4 Design for the full scope

Features are built in the delivery order (§16.3). It mostly follows the priorities in §15, but may place a should-have before a must-have when building them together avoids rework. No decision may force restructuring when a later feature arrives. §5.4 lists what must exist from the start.

### 2.5 Definition of done

An increment is done when:

- It works end to end in the UI and through the REST API (and through MCP once the MCP server exists, §16).
- Authorization is enforced in the application layer and covered by tests (§14.2).
- Unit, integration and relevant end-to-end tests pass in CI.
- The OpenAPI document and the generated TypeScript client are up to date.
- `docker compose up` on a clean machine starts the app, including database migrations.
- The sample data of demo mode shows the new feature (§4.6).
- The build has no warnings; linters and formatters pass.
- The UI works in both themes, at desktop and phone widths, with the keyboard only, and with reduced motion.
- Documentation and ADRs reflect the change.

---

## 3. Glossary

| Term | Meaning |
|---|---|
| Project | A board with its columns, tasks, tags and members. |
| Project key | Short code of a project, unique across the app and never reused, e.g. `WEB` (§7.1). |
| Column | An ordered list of tasks within a project. |
| Done column | The one column of a project whose tasks count as completed; always the last column (§8.2). |
| Task | A work item in a column. |
| Task key | Human-readable task identifier: project key and task number, e.g. `WEB-42`. Not to be confused with a task's internal ID (§11). |
| Task summary | The lightweight form of a task that the board loads for every task (§14.5). |
| Manual order | The order of tasks in a column that users set by dragging. Shared by all members. |
| Sort mode | A personal, per-column view setting that sorts tasks automatically (§8.4). |
| Project role | Owner, Admin, Member or Viewer — a user's role in one project. |
| Admin | The project role. Not to be confused with the system roles below. |
| System role | User, System Admin or Super Admin — a user's app-wide role. |
| Actor | The user on whose behalf an operation runs, together with the access channel (§5.3). |
| Access channel | Browser session, REST API or MCP, determined by the credential a request carries (§6.10). |
| PAT | Personal access token (§6.11). |
| Credential scope | The projects and the kind of access (read-only or read and write, administration reads) that a personal access token or OAuth connection is limited to (§6.11). |
| Re-authentication | Confirming one's identity again, with a 2FA code or the password, before a sensitive action (§6.4). |
| Known device | A browser the user has successfully signed in with before, recognised by a signed cookie (§6.4). |
| Trash | Deleted project items, restorable for 30 days (§8.8). |
| Archive | Completed tasks taken off the board but kept, searchable and restorable (§8.9). |
| Activity log | Per-project record of changes, for project Owners and Admins (§10.1). |
| Audit log | App-wide record of actions that use system permissions, and of security events (§10.2). |
| Presence | Who is currently viewing a project (§9.4). |
| Invite link | A single-use link that lets one person register an account (§6.3). |
| Project invitation | An offer to join a project, which the invited user accepts or declines (§7.4). |
| Project tag | A label on a project itself, shown on its card on the home page; not to be confused with the tags of its tasks (§7.1). |
| Favorite | A project a user has starred, for their own quick access (§13.8). |
| Home page | The page at `/` after signing in: invitations, recent projects and all of the user's projects (§13.8). |

---

## 4. Technical constraints

### 4.1 Fixed technology

| Area | Constraint |
|---|---|
| Backend | C# on .NET 10 (LTS), ASP.NET Core |
| Database | PostgreSQL, accessed through Entity Framework Core |
| Frontend | React with TypeScript in strict mode, built with Vite |
| Architecture | Clean Architecture (§5) |
| API contract | OpenAPI document generated from the backend; TypeScript client generated from it |
| Identity | Built into the app on ASP.NET Core Identity. No external identity providers. |
| Real-time | SignalR |
| MCP | Official MCP C# SDK, Streamable HTTP transport |
| Deployment | Docker: one app image plus PostgreSQL, run with Docker Compose |
| UI language | English only |
| Repository and CI | Public repository on GitHub; CI on GitHub Actions |
| License | GNU Affero General Public License, version 3 or later (AGPL-3.0-or-later) |

### 4.2 Hosting and deployment

- One process serves everything. One container image, built with a multi-stage Dockerfile that builds both frontend and backend.
- `docker-compose.yml` runs the app and PostgreSQL, with named volumes for database data, uploaded files and ASP.NET Core Data Protection keys (otherwise a new container can no longer read what the old one protected with them, such as authenticator secrets).
- `docker compose up` builds the image from the checked-out source. No prebuilt image or registry is required.
- Configuration through environment variables, documented in `.env.example`, including the public base URL of the installation.
- Exactly one app instance. Scaling out is out of scope.
- HTTPS: the app works behind a reverse proxy (forwarded headers, believed only from the proxies the operator lists). An optional Caddy service in a second Compose file obtains certificates automatically. Plain HTTP on `localhost` works for development.
- Database migrations are applied without manual steps, both on first start and on upgrade.

### 4.3 URL layout

Everything is served from one origin:

| Path | Purpose |
|---|---|
| `/` | React app (every path not listed below falls back to it) |
| `/api/...` | REST API |
| `/hubs/...` | SignalR hubs |
| `/mcp` | MCP server |
| `/.well-known/...` | OAuth discovery metadata **[Should]** |
| `/oauth/...` | OAuth endpoints: authorization, token, client registration **[Should]** |
| `/health` | Health check |

Reachable without signing in:

- the sign-in, registration, setup and password reset pages, the static files the React app needs to show them, and the API endpoints these pages use,
- `/health`,
- `/.well-known/...` and the OAuth endpoints under `/oauth/...` that apps call directly, such as the token endpoint **[Should]**.

Everything else requires a signed-in user or a valid token, including the OpenAPI document and the interactive API documentation.

### 4.4 Browser support

Current versions of Chrome, Edge, Firefox and Safari, on desktop and on phones.

### 4.5 Notes on library choices

The final choices are made in the architecture document. Known pitfalls and good fits:

- The swing animation (§8.5) needs a custom drag overlay. Libraries built on native HTML5 drag-and-drop can't animate the drag image, and `react-beautiful-dnd` is deprecated. dnd-kit with Motion is a good fit.
- Frontend server state should live in a query cache (e.g. TanStack Query) that live updates can patch.
- OpenIddict is the natural choice for the OAuth authorization server (§6.12).

### 4.6 Demo mode

To try Flowe without setting it up and filling it by hand, the app can start with sample data.

- **One command:** `docker compose -f docker-compose.demo.yml up --build` runs the demo at `http://localhost:8090`. It is a Compose stack of its own, separate from `docker-compose.yml`'s, whose volumes it never touches. Its database and files live only in memory, so every start begins with fresh sample data and `docker compose -f docker-compose.demo.yml down` leaves nothing behind.
- **The setting** `FLOWE_DEMO=true` turns demo mode on, also for the backend run with `dotnet run`. With demo mode on, the app refuses to start unless its public URL is a loopback address, because the demo accounts' password is published.
- **Sample data:** on an installation whose setup hasn't been completed, the app completes setup itself, without a setup code, and adds:
  - demo accounts: a Super Admin and several users, all with one published password;
  - projects in several colors, with columns, tasks with Markdown descriptions, every priority, due dates relative to the day of the start (some overdue), assignees and completed tasks in the done column;
  - members in every project role;
  - pending project invitations, one of them to the Super Admin;
  - an unused invite link.

  On an installation that is already set up, it adds nothing.
- **Entered like users' own work:** the sample data is entered through the operations users perform, as the demo users in the browser. It obeys every rule and appears in the activity and audit logs as their work.
- **No 2FA requirement for the demo accounts:** the demo accounts are exempt from every 2FA requirement of §6.5: the enrolment during setup, the requirement for System Admins and Super Admins, the global setting and the per-user requirement. They may still enrol. The exemption holds only:
  - for the accounts the demo step created, which it marks as demo accounts when it creates them; a username doesn't make an account a demo account, and no other account is ever exempt;
  - while demo mode is on. Started without `FLOWE_DEMO=true`, the same accounts are subject to every 2FA rule, like any other account.
- **Where the accounts are:** the app writes the demo accounts and their password to its log at every start, and the README lists them. The sign-in page says that this is a demo and where to find the accounts. The server never sends the accounts or the password to the browser.
- **Kept current:** the sample data grows with the features, so the demo shows everything Flowe can do (§2.5).

---

## 5. Architecture

### 5.1 Clean Architecture

| Layer | Responsibility | May depend on |
|---|---|---|
| Domain | Entities, value objects, business rules and invariants, domain events | nothing |
| Application | Use cases (commands and queries), authorization, validation, transaction boundaries, interfaces for infrastructure | Domain |
| Infrastructure | EF Core and PostgreSQL, Identity, file storage, background jobs, token hashing | Application, Domain |
| Presentation | REST endpoints, SignalR hubs, MCP tools — thin adapters only | Application |

- The web host is the composition root: it wires the layers together, configures authentication and serves the built frontend. It may reference every layer to do so. The endpoints and hubs inside it are still presentation code and may use only the Application layer; the architecture tests enforce this.
- Automated architecture tests enforce the dependency rules.
- Suggested layout (the architecture document decides the final structure):

```
src/
  Flowe.Domain/          entities, value objects, business rules, domain events
  Flowe.Application/     use cases, authorization, validation, interfaces
  Flowe.Infrastructure/  EF Core + PostgreSQL, Identity, file storage, jobs
  Flowe.Mcp/             MCP tools (adapter)
  Flowe.Web/             host: REST endpoints, SignalR hubs, auth, serves the React build
web/                     React + TypeScript (Vite)
tests/
docs/
```

### 5.2 One application core for every entry point

- Every operation is implemented exactly once, in the Application layer. REST endpoints, MCP tools and SignalR hubs only translate input and output and call it.
- Authorization, validation and business rules never live in adapters or React components. The frontend may hide controls the user can't use, but only the server enforces permissions.
- Authorization is deny-by-default and checked on every operation.
- As a result, a change made through MCP or the REST API behaves exactly like the same change in the browser, including activity log entries and live updates.

### 5.3 Actor context

Every operation performed on behalf of a signed-in user, or by the system, runs with an actor, consisting of:

- the user on whose behalf it runs — or the system, for background jobs and the emergency command (§6.6), and
- the access channel: browser session, REST API token (with the token's name), or MCP (with the client's name: the token name, or the name of the OAuth connection, §6.12).

The actor is recorded in the activity and audit logs and shown in the UI, e.g. "John (via Claude)" or "Peter (via API token 'Backup script')".

The client name shown is always one the user chose: a token name, or the name the user gave an OAuth connection when approving it (§6.12). A name an OAuth client gives itself is never shown as if it were verified.

Operations without a signed-in user (signing in, registration, setup, completing a password reset) have no actor. Their audit entries identify the requester by IP address (§10.2).

The sample data of demo mode (§4.6) is entered with the demo users as actors, on the browser channel. The app creates these actors itself, at startup; no credential produces them.

### 5.4 Built in from the start

These are expensive to add later. Each must exist from the first milestone that touches the related data, even when the feature that uses it is should-have or nice-to-have:

- Domain events. Activity and audit log entries are written from them in the same transaction as the change; live updates are dispatched after a successful commit.
- Actor context (§5.3) on every operation.
- Soft delete (`DeletedAt`, `DeletedBy`) with global query filters for project items.
- Permissions as data: roles map to permission sets, and code checks permissions, never role names. Custom roles (§7.5) then only add data and UI.
- Fractional ordering keys for tasks and columns (§8.4).
- Optimistic concurrency tokens on editable entities, including checklist items. Moving or reordering a task or column never conflicts with edits to its fields (§9.1). The architecture document chooses the mechanism.
- Per-project task numbering for task keys.
- Board data as lightweight task summaries for every task on the board, with full task details loaded on demand (§14.5).
- A file storage abstraction backed by a Docker volume: avatars now, attachments later.
- A time abstraction (`TimeProvider`); no direct use of the system clock.
- A background job mechanism (trash purge, cleanup of expired tokens and links, log retention).
- Authentication that supports session cookies, personal access tokens and OAuth bearer tokens side by side.

### 5.5 API contract

- The OpenAPI document is generated from code. The TypeScript client and types are generated from it; API types are never written by hand. CI fails when the generated client is out of date.
- Errors use Problem Details (RFC 9457) with stable, machine-readable error codes. Validation errors list every invalid field.
- Every text field has a maximum length. The architecture document defines the limits.
- Collections that users can grow have a maximum count, also defined in the architecture document: tasks, columns and tags per project; tags, assignees, checklist items and attachments per task. Items in the trash count toward the limits; archived tasks don't count toward the task limit (§8.9).

### 5.6 Frontend structure

- Feature-based folder structure. Shared UI components built on design tokens (colors, spacing, radii) used by both themes.
- Server data lives in the query cache; live events update the cache (§9).
- Optimistic UI for moves and edits, rolled back when the server rejects the change.

---

## 6. Users, authentication and administration

### 6.1 User accounts

- **Username:** required, unique (case-insensitive), chosen at registration. Only ASCII letters and digits: no special characters, no diacritics. Users can't change it; users with ManageUsers can (e.g. to fix a typo), after re-authentication (§6.4).
  - **After a change,** the old username keeps working as a sign-in name for that account for 30 days, so the user isn't locked out. When they sign in with it, they see a notice with their new username. During those 30 days nobody else can register or be given the old name; afterwards it becomes available.
  - The change is recorded in the audit log and appears in the user's login history.
- **Display name:** shown throughout the UI; the user can change it. Less restricted than usernames: diacritics, spaces and punctuation are allowed.
  - Display names can look alike (e.g. Latin "a" and Cyrillic "а"). Where telling people apart matters — member search, member lists and the admin area — the username is shown next to the display name.
- **Avatar:** optional image upload with cropping (JPEG, PNG or WebP; validated and re-encoded). Fallback: initials.
- **No email addresses.** Flowe never collects or sends email.
- **Password policy:** at least 12 characters; at least 64 characters allowed; no composition rules; no forced periodic changes; passwords that are easy to guess rejected, using an offline strength estimate that recognises common passwords, dictionary words, names and patterns, and counts the username and display name against the password. How strong a password must be is a setting with three levels, the middle one by default. While a new password is typed, its strength, the strength needed and hints for improving it are shown.
- **Status:** Active, Deactivated or Deleted (anonymized).
- **No guest access.** Every page except sign-in, registration, setup and password reset requires a signed-in user. Everyone else is redirected to the sign-in page.

### 6.2 First-run setup

- While no users exist, the app is in setup mode. On startup it generates a one-time setup code and writes it to the container log. Every page redirects to `/setup`.
- The setup page requires the setup code and creates the first user as Super Admin, including mandatory 2FA enrolment (§6.5).
- When setup completes, the code is invalidated and setup mode can never be entered again. The new Super Admin then signs in on the sign-in page, with the username filled in.

### 6.3 Registration

The registration mode is a setting in the server configuration (an environment variable, §4.2), not in the admin area:

- **Invite-only (default).** The sign-in page offers no registration. Registration works only through a valid invite link; without one, `/register` explains that registration is by invitation only. A link that can't be used (expired, used or revoked) gets the same explanation, so the page never tells which it was.
  - Invite links are created by users with ManageInvites. Each is single-use and expires after a period chosen when creating it: 1, 3, 7, 14 or 30 days, 7 by default.
  - When the user who created an invite link loses ManageInvites (through a role change), is deactivated or is deleted, their unused invite links are revoked. Each revocation is recorded in the audit log.
  - The admin area lists active and used invites (who used them and when); unused invites can be revoked, after confirmation. A revoked invite is deleted.
- **Open.** The sign-in page offers "Create account". Anyone who can reach the app can register, without approval.
  - While registration is open, the app logs a warning at startup that anyone who can reach the server can create an account.
  - Invite links keep working in open mode, and the admin area's Invites section stays available.
- When 2FA is required for all users (§6.5), new users enrol in 2FA as part of registration.
- After registering, the new user is taken to the sign-in page with their username filled in, as after setup (§6.2).

### 6.4 Sign-in and sessions

- Username and password, followed by a 2FA step when 2FA is enabled (authenticator code or recovery code).
- Failed sign-ins show a generic error.
- **Showing the password:** every field where a password is typed (setup, sign-in, and later registration, password changes and resets) has a button that shows the typed password and hides it again. The password starts hidden.
- Rate limiting per IP address and per username that gets stricter with repeated failures. No hard account lockout: usernames aren't secret, so a lockout would let anyone lock out any user, including every Super Admin.
- **Known devices** are counted separately: attempts from a known device of that user are limited per device instead of per username and per IP address. Someone failing passwords for a username therefore can't slow the real user down on their usual devices, and colleagues behind a shared IP address don't slow each other down. A device stops being known when the user's password is changed or reset, when they're signed out everywhere, and when the account is deleted.
- Session cookie: HttpOnly, Secure (when served over HTTPS), SameSite. State-changing requests are protected against CSRF.
- Browser sessions expire 30 days after sign-in, regardless of activity.
- **Sessions:** users see their active browser sessions (browser and device, IP address, sign-in time, last activity), with the current session marked. They can sign out any other session, one at a time, after re-authenticating (below), so someone who has only stolen a session can't sign the real user out. The current session ends with Sign out.
- Users see their login history: successful and failed sign-ins, and changes an admin made to their account (username changes, 2FA resets).
- Changing the password requires the current password, signs out all other sessions, and revokes all of the user's personal access tokens and OAuth grants. Flowe treats a password change as a sign that the account may have been compromised.
- **Re-authentication.** Sensitive actions require the user to have confirmed their identity within the last 15 minutes: with a 2FA code, or with their password if they have no 2FA. Recovery codes don't count: they are only for account recovery (§6.5). Signing in counts as confirming. Otherwise the app asks for the code or password and then carries out the action. A stolen session alone therefore can't create lasting access or destroy data. The actions:
  - own credentials: creating a personal access token, approving an OAuth connection (§6.12), enabling 2FA, signing out another of one's own sessions;
  - other users: creating a reset link, resetting 2FA, changing a username, granting and revoking system roles, deactivating and deleting users;
  - registration: creating an invite link;
  - settings: turning off the global or a per-user 2FA requirement;
  - projects: deleting a project, transferring ownership, and reassigning ownership from the admin area;
  - system access: every request made under AccessProjectContent (§6.7). A Super Admin who works in a project they aren't a member of for longer than 15 minutes is asked again.

  Actions that already ask for the password or a 2FA code (changing the password, disabling 2FA, regenerating recovery codes, deleting one's own account) need nothing extra. Wrong codes and passwords count towards the same limits as at sign-in.

### 6.5 Two-factor authentication (2FA)

- **Method:** authenticator app (TOTP). Enrolment shows a QR code and a manual key, and completes only after a valid code is entered.
- **Recovery codes:** 10 one-time codes, generated at enrolment and shown once. Each replaces one authenticator code; they're the backup for a lost authenticator. Users can regenerate them, which invalidates the old ones and requires 2FA verification. Settings shows how many codes remain and warns when few are left.
- **System Admins and Super Admins can never see, generate or manage anyone's recovery codes.**
- **The 2FA step at sign-in** must be completed within 5 minutes of entering the correct password, with at most 5 wrong codes. Otherwise the user starts again with the password.
- **Wrong codes are throttled per user** wherever codes are entered, with delays that grow up to 1 hour. Known devices (§6.4) are limited per device instead, so an attacker who knows the password can't slow down the real user on their usual devices. The throttle survives a restart of the app.
- **Warning after failed 2FA attempts:** when someone entered the user's password correctly but then failed the 2FA step, the user sees a warning after their next successful sign-in, with the number of attempts and when the last one happened, advising them to change their password.
- **Disabling 2FA** requires the password and a 2FA code, and is impossible while 2FA is required for that user.
- **Requiring 2FA:**
  - Global setting "Require 2FA for all users" (ManageSettings).
  - Per-user requirement (ManageUsers). When the global setting is on, it overrides the per-user setting.
  - The one exception to every rule below is the demo accounts, and only while demo mode is on (§4.6).
  - Always required for System Admins and Super Admins. A user promoted to one of these roles can't use any system permission, on any channel, until enrolled.
  - A user who must have 2FA but hasn't enrolled is taken straight to enrolment after signing in and can't do anything else until it's finished.
  - A user who becomes subject to the requirement while signed in (the global setting is switched on, the per-user requirement is set, they're promoted, or their 2FA is reset) is taken to enrolment the next time they navigate to another page in the browser, e.g. when opening another project. Requests made by the page that's already open, such as opening task details, aren't interrupted.
  - While a user must have 2FA but hasn't enrolled, requests with their personal access tokens and OAuth tokens are refused with an error telling them to enrol in the browser. The tokens work again once enrolment is complete.
- **Resetting 2FA:** only users with ResetTwoFactor (Super Admins) can remove another user's 2FA. If 2FA is required for that user, they must enrol again, as described under "Requiring 2FA" above. The user sees a notice at their next sign-in saying that their 2FA was reset and when, and the reset appears in their login history.

### 6.6 Account recovery

Flowe has no email, so recovery works like this:

| What the user lost | Recovery |
|---|---|
| Authenticator | Sign in with password and a recovery code, then enrol the authenticator again |
| Authenticator and recovery codes | A Super Admin resets the user's 2FA |
| Password | A user with ManageUsers creates a reset link; the user completes it with an authenticator code or recovery code |
| Password and all 2FA methods | A Super Admin resets 2FA, then a reset link is created |
| A Super Admin lost access | Another Super Admin resets their 2FA and creates a reset link. If no Super Admin can sign in at all: the emergency command |

**Reset links**

- Created by users with ManageUsers, for users of lower system rank; Super Admins can also create them for other Super Admins. Nobody can create one for themselves (§6.7). The user who created the link hands it over outside the app.
- When the user who created a reset link loses ManageUsers (through a role change), is deactivated or is deleted, their unused reset links are revoked and the revocations audited. A user waiting for such a link needs a new one from another admin.
- Single-use; expire after 24 hours; creating a new link invalidates the previous one.
- Completing a reset requires 2FA if the user has it enabled. It sets a new password, signs out all sessions and revokes all of the user's personal access tokens and OAuth grants.
- Sessions and tokens keep working until the reset is completed, because most resets are for a forgotten password, not a compromised account. For a suspected compromise, the dialog that creates the link has a checkbox, unchecked by default: "Also sign the user out everywhere and revoke their tokens now". It performs the existing "sign a user out everywhere and revoke their tokens" action (§6.7) together with creating the link.
- "Forgot password?" on the sign-in page explains that a System Admin or Super Admin can provide a reset link.

**Emergency command**

- A command run inside the container (its exact form is defined in the architecture document). For a given active Super Admin account, it removes 2FA and prints a password reset link. It refuses any other account; at least one active Super Admin always exists (§6.7).
- Purpose: recovery when no Super Admin can sign in. Running it requires shell access to the server, which proves control of the installation.
- Recorded in the audit log with the actor "System (emergency command)".

### 6.7 System roles and permissions

Every account has exactly one system role. Rank: Super Admin > System Admin > User. The User role has no system permissions.

| System permission | Allows | Super Admin | System Admin |
|---|---|---|---|
| ManageUsers | List and search users; deactivate, reactivate and delete users (§6.9); create reset links; set the per-user 2FA requirement; change usernames; sign a user out everywhere and revoke their tokens | ✓ | ✓ |
| ManageInvites | Create, list and revoke invite links | ✓ | ✓ |
| ManageSettings | Global 2FA requirement | ✓ | ✓ |
| ViewAuditLog | Read the system audit log | ✓ | ✓ |
| ManageAllProjects | List all projects with metadata (name, key, owner, member count, creation date); reassign ownership (works like an ownership transfer, §7.1: the new Owner must be a project member, and the previous Owner becomes Admin); delete projects. No access to project content. | ✓ | ✓ |
| ResetTwoFactor | Remove a user's 2FA | ✓ | |
| ManageSystemAdmins | Grant and revoke the System Admin and Super Admin roles | ✓ | |
| AccessProjectContent | Open any project with full (Owner-level) permissions | ✓ | |

Rules:

- A user can only use system permissions on themselves and on users of lower system rank. Exception: Super Admins can act on other Super Admins. Examples of self-actions: a System Admin can change their own username; a Super Admin can demote themselves.
- Nobody can create a reset link for themselves or reset their own 2FA, not even a Super Admin. They use their own settings instead, which require the current password or a 2FA code (§6.4, §6.5).
- Reading the audit log follows its own visibility rule (§10.2).
- There is always at least one active Super Admin. Demoting, deactivating or deleting the last one is refused.
- A user without AccessProjectContent can't reassign a project's ownership to themselves.
- For ManageAllProjects, the project's Owner counts as the user acted on. For example, a System Admin can't reassign ownership of, or delete, a project owned by a Super Admin.
- AccessProjectContent works in the browser only, not through the REST API or MCP, and only after recent re-authentication (§6.4). A stolen Super Admin session alone therefore can't read every project.
- Projects a Super Admin isn't a member of are opened from the admin area and are not listed in their navigation menu. Such a Super Admin doesn't appear in the project (members, presence, assignee picker) unless they become a member by accepting a project invitation (§7.4). Every request made under AccessProjectContent is recorded in the audit log as one access. A request means each HTTP request, and each time the user's live connection joins the project (§9.2). Live updates sent to the user afterwards aren't recorded.
- Every action that uses a system permission is recorded in the audit log, including read-only ones such as listing users. The only exception is reading the audit log itself.

### 6.8 Admin area

- Reachable from the user menu by users with at least one system permission.
- Sections: Users, Invites, Projects, Settings, Audit log. Each section is visible only with the corresponding permission.

### 6.9 Deactivation and deletion

**Deactivation** (ManageUsers; reversible)

- The user can't sign in. All sessions end, sign-ins waiting for the 2FA step are discarded, and all personal access tokens, OAuth grants and reset links are revoked. So are the unused invite and reset links the user created for others (§6.3, §6.6).
- The user stays a project member and assignee, marked "Deactivated". History is untouched. Deactivated members can't be newly assigned to tasks.
- Reactivation restores sign-in. Revoked tokens stay revoked.
- If a deactivated user owns projects, a user with ManageAllProjects can reassign ownership.

**Deletion** (by the user in settings, confirmed with password and 2FA; or by a user with ManageUsers)

- The account is anonymized, not removed:
  - username and display name are replaced with a "Deleted user" placeholder; the original username, and any old username still working as a sign-in name (§6.1), become available again immediately,
  - unused invite and reset links the user created for others are revoked (§6.3, §6.6),
  - avatar and personal settings are removed,
  - every credential is deleted or invalidated: sessions, sign-ins waiting for the 2FA step, personal access tokens, OAuth connections and their tokens, reset links, the 2FA secret and recovery codes; known devices stop being recognised (§6.4),
  - project memberships, pending project invitations and task assignments are removed.
- Activity log, audit log and "created by" references keep pointing to the anonymized account, by its internal ID. Audit log entries keep the values they recorded, such as old usernames and IP addresses, because the audit log is a security record (§10.2). They're removed only when their retention period ends (§10.3).
- Refused while the user owns projects: ownership must be transferred or the projects deleted first.

### 6.10 Access channels and sensitive operations

There are three access channels. The channel of a request is determined by the credential it carries:

- **Browser session:** the session cookie issued at sign-in. The web app calls the REST API under `/api` with it.
- **REST API:** a REST API-type personal access token.
- **MCP:** an MCP-type personal access token, or an OAuth token **[Should]**.

| Category | Examples | Browser | REST API token | MCP |
|---|---|---|---|---|
| Project and board work | Everything governed by project permissions except the rows below: tasks, columns, tags, listing members and pending invitations, restoring from trash, project name and description. Also creating a project and listing one's own project invitations | ✓ | ✓ | ✓ |
| Personal settings | Display name, avatar, regional settings, personal sort modes | ✓ | ✓ | ✓ |
| Read-only administration | Listing users, invites and projects in the admin area; reading the audit log | ✓ | ✓ | ✓ |
| Membership | Inviting members, changing or revoking invitations, changing roles, removing members; accepting or declining one's own project invitations; leaving a project | ✓ | ✗ | ✗ |
| Destructive and administrative | Deleting a project, permanently deleting from trash, transferring ownership, admin-area operations that change data and aren't listed in the next row | ✓ | ✗ | ✗ |
| Sign-in and credentials | Own password, 2FA, recovery codes, sessions, tokens, connected apps, deleting one's own account. For other users: reset links, 2FA resets, changing usernames, ending sessions, revoking tokens | ✓ | ✗ | ✗ |
| Anonymous | Operations without a signed-in user (§5.3): signing in, registration, setup, completing a password reset, and the OAuth endpoints that apps call directly (§4.3) | ✓ | — | — |
| Internal | Work only the system does, as the System actor (§5.3): background jobs such as the trash purge, and the emergency command (§6.6) | ✗ | ✗ | ✗ |

- The examples aren't exhaustive. Every operation belongs to exactly one category; the architecture document lists the category of every operation.
- **Internal operations** can't be called through any channel. Only the app itself (its background jobs) and the emergency command run them, and they can't be reached with any credential.
- **Membership is browser-only** because it decides who can see a project's data. A leaked token, or an agent misled by text it has read, could otherwise add an outsider to a project or remove its members. Tokens and agents can still list members and invitations.
- Enforced in the Application layer based on the actor's channel (§5.3), with a clear error code.
- The MCP server doesn't expose tools for operations it may not perform.
- Tokens only work on their own channel: REST API tokens only under `/api`, MCP tokens only at `/mcp`.
- A credential's scope (§6.11) narrows what a token or OAuth connection may do further.

### 6.11 Personal access tokens

- Created in settings (browser only, with re-authentication, §6.4) with a name, a type (REST API or MCP), a scope (below) and an expiration date. Expiration is required: default 90 days, maximum 1 year.
- Shown once, at creation. Stored only as a hash.
- A recognizable prefix that differs per type (e.g. `flowe_api_…`, `flowe_mcp_…`), so secret scanners can detect leaked tokens.
- A token acts as its owner, with the owner's current permissions limited by the token's scope, checked on every request. Deactivating the user stops all their tokens.
- **Scope.** Every token, and every OAuth connection (§6.12), is limited to what the user chose when creating it:

  | Choice | Options | Default |
  |---|---|---|
  | Projects | Selected projects, or all projects including future ones | Selected projects |
  | Access | Read-only, or read and write | Read-only |
  | Administration | Whether it may use the user's read-only administration permissions (§6.10), such as listing users or reading the audit log. Offered only to users who have such a permission. | Off |

  - A credential limited to selected projects sees and changes nothing outside them: other projects answer as if they didn't exist for it, and lists such as the user's projects and My tasks show only the selected ones. Creating a project needs a credential with access to all projects.
  - A read-only credential can only read. Changes are refused with a clear error.
  - The scope can't be changed later; the user creates a new token instead. A project that is deleted disappears from every scope.
  - The scope never adds anything: a credential can do at most what its user may do on its channel (§6.10).
- Settings lists tokens with type, scope, creation date, expiration date and last use. Users can revoke any of them, or all at once.
- Creation and revocation are recorded in the audit log. Expired tokens are cleaned up.
- Rate-limited per token and per user (§14.3).

### 6.12 OAuth 2.1 for MCP [Should]

- Flowe acts as the OAuth authorization server for its MCP endpoint, following the authorization part of the MCP specification current at implementation time (protected resource metadata, authorization server metadata, authorization code flow with PKCE, and the client registration methods it defines).
- Any OAuth-capable MCP client can connect. Clients register themselves automatically, using whichever registration method they support; nobody registers them by hand.
- Users sign in with the normal sign-in, including 2FA, and approve the client on a consent screen (with re-authentication, §6.4). The screen shows:
  - the name the client gives itself, marked as unverified, and the client's domain when Flowe can verify it;
  - prominently, where access will be sent: the host name of the client's redirect address, or "an app on this computer" for local addresses;
  - a warning to approve only a connection the user started themselves a moment ago. A link that opens this screen can come from anyone, and the client's name proves nothing.
- On the consent screen, the user names the connection and chooses its scope (§6.11). The name is prefilled with the client's own name and can be changed. Actions made through the connection show this name, e.g. "John (via My Coding Agent)".
- The operator can restrict which clients may be approved, with a list of allowed redirect host names in the server configuration. By default any client may be approved.
- Every connection belongs to exactly one user. Everything done through it is traceable to that user and that connection.
- When client registration requires Flowe to fetch a document from the client's address, the request refuses addresses in private networks and is limited in time and size.
- Access tokens are bound to the MCP endpoint and rejected anywhere else. The MCP server never passes tokens on to other services.
- Settings → "Connected apps" lists the user's connections by name, with the verified domain where known, the redirect host, the scope, the authorization date and last use. Users can revoke any of them, or all at once.
- Authorizations and revocations are recorded in the audit log.

### 6.13 Further authentication features [Nice]

- **Reset request from the sign-in page:** "Forgot password?" creates a request that appears in the admin area. After verifying the person outside the app, a user with ManageUsers approves it, and the user continues the reset on the same screen (2FA still required).
- **Passkeys:** signing in with a passkey as a full alternative to password plus 2FA. Requires HTTPS and a domain name.
- **OAuth for the REST API:** third-party apps get REST access through the same authorization server.
- **Service accounts:** non-human accounts for automation, managed by users with ManageUsers. They can't sign in interactively, use tokens created by such a user, and can be project members.

---

## 7. Projects and membership

### 7.1 Projects

- Any user can create projects. The creator becomes the Owner.
- **Project limit:** a user can own at most a configured number of projects: 100 by default, set in the server configuration, where 0 means no limit. Creating a project, or receiving ownership through a transfer or reassignment, is refused beyond the limit with a clear error. The limit stops one account from filling the database.
- Every project has an internal unique ID.
- Fields: name (required), description (optional, Markdown), project key, color, icon, project tags **[Should]**.
- **Color and icon:** chosen when creating the project and changeable in its settings. The color comes from the tag palette (§8.6) and tints the project's icon wherever the project is shown. Until project icons exist **[Nice]**, every project shows the same placeholder icon.
- **Project tags [Should]:** labels that describe the project itself (e.g. "Design", "Q1"), shown on its card on the home page (§13.8). Each has a name and a color from the tag palette; names are unique within the project (case-insensitive). They are separate from the tags of the project's tasks (§8.6). They can be added when creating the project, and afterwards they are created, renamed, recolored and deleted in the project settings with ManageProject. They are shown in the order they were created. Deleting a project tag works like removing a tag from a task (§8.3): the tag disappears at once and a popup offers "Undo" with a countdown; the deletion is sent to the server when the countdown runs out, and is then permanent, without trash.
- **Names are not unique.** Two projects may have the same name; a uniqueness check would also reveal projects the user can't see. Navigation and search show the project key next to the name to tell projects apart.
- **Project key:**
  - 2–7 uppercase ASCII letters and digits, with at least one letter; it may start with a digit. Unique across the app. The limit keeps task keys within 12 characters up to task number 9999 (`WEBSITE-1234`). Task numbers have no upper limit; above 9999, a task key simply gets longer.
  - Task keys are the project key plus a number (`WEB-42`). The number suffix is what distinguishes a task key from names and titles in any text.
  - Generated from the project name and prefilled when creating the project. Generated keys are short (2–4 characters) with diacritics removed: initials of multi-word names (Marketing Website → `MW`) or the start of a single-word name (Website → `WEB`, Úkoly → `UKO`). Collisions get a number appended (`WEB2`), which can make a generated key longer than 4 characters but never longer than the 7-character maximum. Names that don't yield a valid key (e.g. names without usable letters) get a generic key such as `P1`.
  - The user can edit the generated key only while creating the project. The key never changes afterwards.
  - **Keys are never reused.** When a project is deleted, its key is retired permanently, so old references (bookmarks, links, agent conversations) can never point to another project's tasks.
  - Uniqueness covers both existing and retired keys. A unique database index enforces it, including when two projects are created at the same moment. The Application layer checks availability before saving to give a friendly error, and reports a unique-index violation as the same error. Keys are stored in uppercase, and input is converted to uppercase.
  - The creation dialog checks availability while the user types. A generated key is always free when shown; if it's taken before saving, the next free key is used automatically. A key typed by the user that's no longer free shows an error.
  - The error only says "This key isn't available", without revealing which project uses it.
  - This check deliberately reveals that *some* project uses or used a key. That's acceptable because it reveals nothing else, but the check is rate-limited per user so it can't be used to list all keys.
- **Creation dialog:** name, project key, description, color, icon and project tags **[Should]**. Project tags added there are saved with the project when it's created. On phones, like the create-task dialog (§8.3), "Cancel" and "Create" are in the sheet's header.
- New projects start with three columns: "To Do" (blue), "In Progress" (amber) and "Done", which is the project's done column (§8.2).
- **Project settings:** opened from the board's options menu (§8.1) and the project card's options menu (§13.8), for users with ManageProject or ManageTags. Each section is shown only with its permission:
  - name, description, color and icon (ManageProject); the project key is shown but can't be changed;
  - project tags **[Should]** (ManageProject);
  - task tags (ManageTags, §8.6);
  - a "Danger zone" with ownership transfer and project deletion (ManageProject).

  A user with ManageTags but not ManageProject, such as a Member, therefore sees only the task tags. On the board the settings open over it at `/p/{key}?settings`. Saving changes closes the settings and opens Project details, which show the result.
- **Project details** (View): a read-only dialog over the board at `/p/{key}?details`, opened by the project's icon and name in the board header, or from "Project details" in the board's options menu (§8.1). It shows the project's icon in its color, name and key, project tags **[Should]**, the full description rendered from Markdown, the Owner, the members (count and avatars, linking to the Members dialog), the number of tasks, when and by whom the project was created, and when anything in it last changed. Users who can open the project settings also see a "Project settings" button there.
- **From the project card** (§13.8), Project details and the project settings open over the home page, which keeps its address.
- **Ownership transfer** (ManageProject): the Owner picks another member, who becomes Owner; the previous Owner becomes Admin. Requires confirmation.
- **Deletion** (ManageProject or ManageAllProjects): permanent and immediate, without trash. The user confirms by typing the project name. Removes all content, including trash, files and the project's activity log. Browser only (§6.10). Recorded in the audit log.

### 7.2 Project roles and permissions

| Permission | Allows | Owner | Admin | Member | Viewer |
|---|---|---|---|---|---|
| View | See the project, board, tasks, tags, members and presence | ✓ | ✓ | ✓ | ✓ |
| CreateTask | Create tasks in any column | ✓ | ✓ | ✓ | |
| UpdateTask | Edit task fields; move tasks within and between columns; set assignees; add and remove tags on tasks; edit checklists and attachments; archive and unarchive tasks | ✓ | ✓ | ✓ | |
| DeleteTask | Delete tasks; restore deleted tasks from the trash | ✓ | ✓ | ✓ | |
| ManageTags | Create, rename, recolor, delete and restore the project's task tags (§8.6) | ✓ | ✓ | ✓ | |
| ManageColumns | Create, rename, reorder, configure, delete and restore columns | ✓ | ✓ | | |
| ManageMembers | Invite and remove members and change their roles (§7.3) | ✓ | ✓ | | |
| ViewActivityLog | Read the project activity log and task history | ✓ | ✓ | | |
| PurgeTrash | Permanently delete items from the trash | ✓ | ✓ | | |
| ManageProject | Project settings except task tags, including project tags (§7.1); ownership transfer; project deletion | ✓ | | | |

- Every project has exactly one Owner. The Owner role is given only to the project's creator and through ownership transfer, including reassignment from the admin area by a user with ManageAllProjects (§6.7).

### 7.3 Rank rules

Rank: Owner > Admin > Member > Viewer.

- With ManageMembers, a user can only invite, remove or change members ranked below themselves, and can only assign roles ranked below their own. As a result, only the Owner can make someone an Admin, or a Super Admin using AccessProjectContent, which grants Owner-level permissions (§6.7).
- The Owner can't leave the project or be removed. They must transfer ownership first.

### 7.4 Membership

- Members are invited: search active users by username or display name and send them a project invitation. The role defaults to Viewer and can be changed in the same dialog, within the rank rules (§7.3).
- Nobody becomes a member of a project without their consent: the invited user becomes a member only by accepting the invitation. The project then appears in their navigation menu (live, §9.2).
- **Project invitations:**
  - Shown in the invited user's navigation menu with Accept and Decline buttons; the menu button shows how many are pending (§13.2).
  - Don't expire. An invitation stays pending until it's accepted, declined or revoked.
  - A user has at most one pending invitation per project. Members can't be invited.
  - Users with ManageMembers see pending invitations in the Members dialog, where they can revoke them (after confirmation) or change the offered role, within the rank rules (§7.3). Other members see only members.
  - Declining removes the invitation. No notification is sent; the decline is visible in the activity log. The user can be invited again later.
  - Sending, changing and revoking invitations, accepting and declining them, changing roles, removing members and leaving a project are available in the browser only (§6.10). Listing members, pending invitations and one's own invitations works on every channel.
  - Sending, accepting, declining and revoking invitations are recorded in the activity log.
- Changing a member's role to one without UpdateTask, such as Viewer, requires confirmation and removes their task assignments, because such members can't be assigned (§8.3).
- Removing a member requires confirmation and also removes their task assignments. **[Should]** If they have the project open, they're taken off it with a message (needs live updates, §9.2).
- Any member except the Owner can leave a project with "Leave project" in the project's options menu, on the board (§8.1) and on the project card (§13.8), after confirmation. Leaving also removes their task assignments. The Members dialog has no Leave button.

### 7.5 Custom roles [Nice]

- Owners can define additional project roles with any set of permissions except ManageProject, each with a position in the rank order below Owner.
- Built-in roles can't be deleted.

---

## 8. Board

### 8.1 Layout

- Columns side by side, scrolling horizontally. Each column scrolls vertically.
- The done column (§8.2) is pinned to the right edge of the board, outside the columns that scroll, so it stays in view. Its header has a button that collapses it into a narrow strip at the right edge, showing its name and task count, and expands it again. Each browser remembers whether it is collapsed; the setting isn't stored on the server. On phones, where one column fills the screen (§13.5), the done column is simply the last one, and isn't collapsed.
- The board fills the window below the board header, and its columns end above the bottom of the window, so they never scroll out of view with the page. On desktops the footer stays in view below the board; on phones it follows below the window's bottom edge.
- Board header: project name and key, presence avatars **[Should]**, filters **[Should]**, buttons for Members, Trash **[Should]** and Archive **[Should]**, and an options menu ("…") at the top right with "Project details", "Activity" (§10.1), "Project settings" (§7.1) and "Leave project" (every member but the Owner, §7.4). Each button and menu item is shown only with the required permission.
- Column header: the column's color (§8.2), name, task count, WIP limit warning **[Should]**, personal sort menu, column menu (ManageColumns).
- Each column except the done column has a "New task" control (CreateTask) below its header, which opens the create-task dialog (§8.3). Tasks reach the done column by being moved there. The columns that scroll end with "Add column" (ManageColumns), a narrow full-height button just before the pinned done column; on phones it is also a "+" at the end of the column tabs (§13.5), before the done column's tab.
- The project's icon and name in the board header are one button that opens Project details (§7.1); a screen reader announces it as "Project details" with the project's name. The project key and the favorite star beside the name aren't part of it.
- The board header doesn't show the project's description; it is shown in Project details (§7.1).

### 8.2 Columns

- Create, rename, recolor, reorder by dragging the column header, configure and delete (ManageColumns).
- **Color:** every column has a color from the tag palette (§8.6), shown as a dot before its name. A column added with "Add column" is slate. The done column is always green: it shows a check instead of the dot and is tinted green, and its color can't be changed.
- **Adding a column:** "Add column" creates a column at once, without asking for a name. It gets the placeholder name "Column N", with the smallest N from 1 up that no column of the project uses (case-insensitive), and is placed last before the done column. It is renamed and configured afterwards in its column menu.
- **Column menu** ("…" in the column header, ManageColumns): "Rename column", which turns the name in the header into a field (Enter or leaving the field saves, Esc cancels); with a mouse, double-clicking the name does the same; "Change color", which opens the palette; "Move left" and "Move right", which move the column one place and are the keyboard's way to reorder columns (§13.6); the column's settings, as they arrive (WIP limit **[Should]**); and "Delete column". The first column has no "Move left", and the last column before the done column no "Move right". The done column's menu has only "Rename column" and its settings.
- Column names are unique within a project (case-insensitive). Creating or renaming a column with the name of a column in the trash is refused with a message that offers to restore that column.
- **Done column:** every project has exactly one, created with the project as "Done" (§7.1). Tasks in it are completed and are never shown as overdue. It can be renamed and configured like any other column, but it can't be deleted, and it is always the last column on the board: its header can't be dragged, and no column can be moved after it. "Completed at" changes only when a task moves into or out of the done column (table below).
- **WIP limit [Should]:** an optional maximum number of tasks. Exceeding it shows a warning on the column but doesn't block anything.
- **Deletion:** the column and all its tasks go to the trash (§8.8). Requires confirmation when the column contains tasks. The done column can't be deleted.

| Task moves | Completed at |
|---|---|
| From another column to the done column | Set to the current time |
| From the done column to another column | Cleared |

- Creating a task in the done column sets "Completed at" to the creation time.
- Restoring a task from the trash counts as a move from the column it was deleted from to the column it's restored to, using the table above.

### 8.3 Tasks

| Field | Rules |
|---|---|
| Task key | `<project key>-<number>`, e.g. `WEB-42`. Assigned at creation, never changes, unique across the app. Numbers are never reused: they keep counting up, even after a task is permanently deleted |
| Title | Required |
| Description | Optional, Markdown |
| Priority | Required: Low, Normal, High or Critical. Default: Normal |
| Due date | Optional. Date and time, time-zone aware (§14.4) |
| Assignees | Zero or more project members whose role has UpdateTask. Viewers can't be assigned |
| Tags | Zero or more of the project's tags (§8.6), not its project tags (§7.1) |
| Created at, created by | Set by the system |
| Updated at | Set by the system on every change to the task: field edits, assignees, tags, checklist items, attachments, and moves to another column. Only reordering within a column doesn't change it. |
| Completed at | Set by the system (§8.2) |
| Column and position | Changed by moving the task |

- Tasks can be created in every column (CreateTask): through the REST API and MCP in any column, in the web app with "New task" in every column except the done column (§8.1). Creating a task needs only a title; the other fields can be filled in at once or afterwards.
- A new task is placed at the top of its column's manual order (§8.4).

**Create-task dialog**

- Opened by a column's "New task" control; the task is created in that column. The dialog has no query string of its own: until "Create", the task exists only in the dialog, not on the server.
- Looks like the task detail dialog in edit mode, with every field of a task that users fill in: title, description, priority and due date, and the lists: tags, assignees, checklist items and attachments (§8.3, §8.10), once they exist. It has a "Create" button instead of "Save", and no options menu.
- Nothing is saved until "Create": the fields and the lists are saved together, as one new task, so removing an item from a list before that takes effect at once, without the "Undo" popup. Attachments uploaded in the dialog are discarded when it's cancelled.
- Closing the dialog with anything entered asks first, as in edit mode: "Discard" or "Keep editing".
- **[Nice]** Task keys written in Markdown (e.g. `WEB-42`) are rendered as links to the task when the task exists and the reader can view it.

**Task card**

- The whole card starts a drag. With a mouse, a drag starts once the pointer has moved a small distance while the button is held anywhere on the card; on touch, after a long press anywhere on the card, so a swipe still scrolls (§13.5).
- The top part holds information only, no controls: the priority indicator, the task key, and when the task last changed: "Edited …" from "Updated at", or "Completed …" from "Completed at" for a task in the done column. The title is in the body.
- **Priority indicator:** an icon whose shape and color differ per level (e.g. signal bars), with colors from a dedicated priority palette, separate from the tag palette. The level name appears in its tooltip and in the detail dialog, so color is never the only signal. Priorities are told apart from tags by form: a solid icon in the card's top part, while tags are tinted chips in the body (§8.6).
- The body shows the title, a short plain-text preview of the description, tags, assignee avatars and the due date. The server removes the Markdown formatting and cuts the text at a word boundary; the card shows at most a few lines of it. The formatted description is shown in the task detail dialog.
- Overdue dates and dates due within 24 hours are highlighted (never for tasks in the done column). Resting the pointer on a due date shows how long is left, such as "Due in 3 days" or "Overdue by 2 hours".
- Checklist progress and attachment count are shown when present **[Nice]**.
- Cards of tasks in the done column are compact: they show the title, tags, assignees, checklist progress and attachment count, but no description preview and no due date.
- Activating the card opens the task detail dialog: clicking or tapping anywhere on it, including the top part, when released without starting a drag, or pressing Enter when it's focused. This works the same on every device.

**Task detail dialog**

- Opens over the board. The task key is in the board's query string, e.g. `/p/WEB?task=WEB-42`, so the open dialog can be linked to; closing it removes the parameter.
- Shows all fields and lets the user edit those their permissions allow, in two modes:
  - **View mode**, in which the dialog opens: the fields are shown formatted and read-only, except tags, assignees, checklist items and attachments, which can be changed in place.
  - **Edit mode**, entered with "Edit" in the options menu (UpdateTask): title, description, priority and due date become a form, saved together with one "Save" button or discarded with "Cancel".
  - Closing the dialog in edit mode with unsaved changes, in any way (its close button, Esc, the browser's back button), asks first: "Discard" closes it and drops the changes, "Keep editing" returns to the form with the changes intact.
- **Options menu:** the dialog's header has an options menu ("⋯") with Edit, Archive or Unarchive (§8.9) and Delete, each shown only with its permission; the menu is hidden when it would be empty. Edit is left out in edit mode. The menu keeps Delete away from the dialog's close button, so a slip can't delete a task. It is the only place to delete a task: the task card has no options menu.
- Changes to tags, assignees, checklist items and attachments are saved immediately in both modes, each as its own change, e.g. ticking a checklist item. Each tag, assignee, checklist item and attachment has a remove button (UpdateTask), and checklist items have a drag handle for reordering; §13.5 says when these controls are shown.
- **Adding tags and assignees:** the "Add" button next to the task's tags or assignees opens a picker: a list of the project's tags, or of the members who can be assigned (§8.3, Assignees), with a search field. Entries the task already has are marked as added. The picker toggles: choosing an unmarked entry adds it, choosing a marked one removes it, with the same "Undo" popup as the remove buttons. On phones the picker is a sheet.
- **Tags and assignees on phones:** the dialog shows each as one line, chips or avatars that don't fit collapse into a "+N" chip, so they never lengthen the dialog. Tapping the line opens a sheet that lists the task's tags or assignees, each with its remove button, and an "Add" button that opens the picker.
- **Checklist and attachments on phones:** checklist items are ticked by tapping them, and attachments open when tapped. An "Edit" button on the heading of each list shows the remove buttons of all its items, and the drag handles of checklist items; "Done" hides them again.
- **Undo for removals:** removing a tag, assignee, checklist item or attachment hides it at once and shows a popup with "Undo" and a line that shrinks to show the time left, 5 seconds. The countdown pauses while the popup is hovered or has keyboard focus. The removal is sent to the server only when the time runs out, so "Undo" just cancels it, and until then other users still see the item. Each removal gets its own popup; at most three are shown, and a fourth sends the oldest at once. Leaving the page or signing out sends pending removals immediately.
- **Description:** shown in full, in an area that grows with the text up to a maximum height and then scrolls independently of the rest of the dialog. A long description never pushes the other fields out of reach, which matters most on phones.
- **Markdown editor:** a plain text area with a Preview tab and a toolbar whose buttons insert Markdown: bold, italic, heading, bulleted list, numbered list, checklist, link and code. Each button also has its usual keyboard shortcut, e.g. Ctrl/⌘+B for bold. On phones the toolbar isn't part of the field: while the text area has focus and the on-screen keyboard is open, it sits above the keyboard, scrolls sideways, and ends with "Done", which closes the keyboard. In edit mode on phones, "Cancel" and "Save" are in the sheet's header.
- **Long lists:** checklist items, attachments, tags, assignees and the history each have a maximum height, so a task with many of them doesn't lengthen the dialog much. Beyond it the list scrolls on its own, and its heading shows how many items it holds. The dialog is designed for the maximum counts (§5.5).
- Tasks are moved only on the board. The dialog shows the task's column but doesn't change it.
- Buttons and controls the user's permissions don't allow are hidden, so a Viewer sees the task read-only.
- Shows created, updated and completed metadata and, for users with ViewActivityLog, the task's history.

### 8.4 Ordering and sorting

- **Manual order** is shared by all members and stored as fractional ordering keys, so a move updates only the moved task. Moves are expressed as "move task T to column C between tasks A and B", never as absolute indexes.
- **Sort mode** is a personal setting per user and column, stored on the server so it follows the user across devices. Modes:
  - Manual (default)
  - Title A–Z; Title Z–A
  - Newest first; Oldest first (by creation date)
  - Recently updated
  - Due date, soonest first; tasks without a due date last
  - Priority, Critical first
- Ties in every mode fall back to the manual order, so the order is always deterministic.
- The server returns tasks in manual order; the client applies the user's sort mode.
- **Dragging a card within an automatically sorted column** changes nothing. A popup explains that reordering requires manual sorting and offers to switch the column to manual.
- **Dropping a card from another column into an automatically sorted column** places it at the bottom of the manual order. The card animates into its sorted position (§8.5 covers off-screen positions).

### 8.5 Drag and drop

- **Swing animation:** while a card is dragged, it swings like a card held at the point where it was grabbed. It tilts according to the direction and speed of its horizontal movement across the board, auto-scrolling included, up to a capped angle. Held in its top half, it hangs from that point and the bottom trails behind; held in its bottom half, the top trails behind, so it tilts the other way. A card picked up with the keyboard is held at the centre of its top edge. When the movement slows down or stops, it settles back upright with a spring motion.
- On drop, the card settles smoothly into place, and the other cards make room smoothly.
- **Off-screen target:** when a card's new position is off-screen (e.g. automatic sorting places it at position 480), the animation stays short: the card glides out towards the edge, the column jumps to the target area, and the card glides into its spot. Keyboard focus follows the card. No data is loaded for this (§14.5).
- Dragging to off-screen positions, auto-scrolling while dragging, and keyboard moves work the same in virtualized columns (§14.5).
- Moves appear immediately (optimistic UI) and are rolled back with a message if the server rejects them, e.g. because the target column was deleted meanwhile.
- Drag positions are not sent to other users. They only see the final move (§9.2).
- Works with mouse, touch (a long press anywhere on the card) and keyboard.
- With reduced motion (system setting or user setting), the swing and glide animations are replaced by minimal transitions. A card moved off-screen jumps straight to its new position and is highlighted there.

### 8.6 Tags

- Tags belong to a project. Names are unique within the project (case-insensitive). Each tag has a color from a predefined tag palette.
- **Order:** the project settings list the tags in the order they were created, so a new tag appears last; the tag picker lists them by name. A task shows its tags in the order they were added.
- Tags are shown as chips with a translucent look: a tinted background with text in the same hue. The tints are pre-blended solid colors defined for each theme, not real transparency, so contrast never depends on what's behind the chip. An automated test checks that every palette color meets WCAG AA text contrast (4.5:1) in both themes, including on the trash view's tinted backgrounds (§8.8).
- Creating, renaming, recoloring and deleting tags: ManageTags, in the Task tags section of the project settings (§7.1).
- **Creating a tag from a task:** with ManageTags, the tag picker of the task detail dialog also creates tags. When the search text matches no tag name, the picker offers "Create tag" with that name and a choice of palette colors; choosing a color creates the tag and adds it to the task (which also needs UpdateTask). If a tag with that name is in the trash, the picker offers to restore it instead.
- Adding a tag to or removing it from a task: UpdateTask.
- Deleted tags go to the trash. While there, they're hidden from tasks; restoring a tag brings back its task assignments.
- Creating a tag with the same name as a tag in the trash restores that tag, including its task assignments, and applies the new tag's settings (e.g. its color).
- Renaming a tag to the name of a tag in the trash is refused with a message that offers to restore that tag.

### 8.7 Board filters [Should]

- Personal, client-side filters: assignee (including "Me"), tags, priorities, due date (overdue, today, this week, none) and text (title, description, task key).
- The text filter matches titles and task keys instantly in the browser. Matches in descriptions come from a server search, because the board doesn't load full descriptions (§14.5).
- Filters can be combined, are clearly indicated when active, and can be cleared with one action.
- Dragging a card within a filtered column places it directly after the visible card above the drop position, or at the top of the column if there is none. While dragging in a filtered column, the user is reminded that filters are active and some cards are hidden.

### 8.8 Trash and undo [Should]

**Rules**

- Deleted tasks, columns and tags go to the project's trash and are hidden everywhere else. Deleting a column moves all its tasks to the trash with it.
- A task always belongs to a column, either on the board or in the trash. No task can exist without a column.
- Visibility and restoring:
  - Tasks: DeleteTask.
  - Columns, with their tasks: ManageColumns. Every task inside a deleted column, including tasks deleted on their own before the column was deleted, is visible only to users with ManageColumns.
  - Tags: ManageTags.
- Restoring a column restores the tasks deleted together with it. Tasks deleted on their own before the column was deleted stay in the trash.
- Restoring a task whose column is in the trash offers two choices: restore the column too, or move the task to a column on the board.
- Restored items return to their previous position where possible.
- Permanent deletion (PurgeTrash, with confirmation): single items, or the whole trash. Permanently deleting a column also permanently deletes every task in it, including tasks deleted on their own.
- Items are permanently deleted automatically 30 days after deletion.
- After deleting something, a popup with "Undo" restores it immediately.

**Trash view**

- A page of its own at `/p/{key}/trash`, an alternative view of the board, opened by the Trash button in the board header (§8.1). Its header has "Back to board" and, with PurgeTrash, "Empty trash".
- Looks like the normal board but shows only deleted items, read-only: no dragging. Restoring and permanent deletion are done with buttons or a menu on each item.
- Shows only columns that are deleted or contain deleted tasks, in board order. Every task is shown in its own column. A column that isn't deleted appears normally, without a tint, as the container for its deleted tasks.
- Deleted columns: a light red fill, a dashed red outline and a "Deleted" label in the header.
- Deleted tasks: the normal card, without a tint. Everything on the page is in the trash, and the card's "Deleted" label marks it.
- All trash items have a subdued look, achieved with colors that still meet WCAG AA contrast, not with transparency.
- Color is never the only signal: every deleted item shows a "Deleted" label or icon with who deleted it, when, and how many days remain until permanent deletion. Tasks deleted on their own show their own deletion info; tasks deleted together with their column show the column's.
- **Deleted tags** appear in a row at the top of the trash view (only with ManageTags): struck-through chips showing who deleted them, when and how many tasks used them, with buttons to restore or permanently delete. Deleted tasks that carry a deleted tag show that chip struck through.
- What each user sees follows the visibility rules above.

### 8.9 Archive [Should]

Archiving takes completed tasks off the board without deleting them, so the done column doesn't grow without limit.

- Only tasks in the done column can be archived. Archiving and unarchiving require UpdateTask.
- Tasks are archived:
  - one at a time, from the task detail dialog,
  - all at once with "Archive all" in the done column's menu,
  - automatically, through an optional setting of the done column (ManageColumns): a background job archives tasks completed more than a chosen number of days ago.
- An archived task keeps its task key, fields, column and "Completed at". It isn't shown on the board, isn't part of the board's task summaries (§14.5), and doesn't count toward the column's task count or WIP limit.
- Archived tasks can't be edited or moved; to change one, unarchive it first.
- The Archive view (board header, View) lists the project's archived tasks, most recently completed first, with paging and text search. Selecting one opens the task detail dialog, which offers "Unarchive".
- Unarchiving returns the task to the bottom of its column's manual order.
- Task keys of archived tasks keep working, in links (§8.3) and in lookups through the REST API and MCP. Task search and lists in the REST API and MCP leave archived tasks out unless the request asks for them.
- Deleting an archived task, or the column it belongs to, moves it to the trash like any other task (§8.8). Restoring it returns it to the archive.
- Archiving and unarchiving are recorded in the activity log and appear live for everyone with the project open (§9.2).

### 8.10 Checklists and attachments [Nice]

- **Checklists:** an ordered list of items on a task, each with text and a done state. Edited with UpdateTask. Progress is shown on the card.
- **Attachments:** files on a task. Adding and removing requires UpdateTask; downloading requires View. Configurable size limit, image previews, stored through the file storage abstraction. Attachments follow their task into and out of the trash.
- **Storage quota:** the attachments a user has uploaded count towards a per-user quota, 2 GB by default, set in the server configuration, where 0 means no limit. Attachments in the trash count until they are permanently deleted. An upload that would exceed the quota is refused with a clear error, and Settings shows how much of the quota is used. The quota stops one account from filling the disk.

### 8.11 Confirmations

| Action | Confirmation |
|---|---|
| Delete a task or tag | "Undo" popup **[Should]**. Until the trash exists: confirmation dialog |
| Remove a tag, assignee, checklist item or attachment from a task | "Undo" popup with a countdown; the removal is sent when it runs out (§8.3) |
| Delete a project tag | "Undo" popup with a countdown; the deletion is sent when it runs out and is permanent (§7.1) |
| Close the task detail dialog with unsaved changes | Confirmation dialog: "Discard" or "Keep editing" (§8.3) |
| Delete a column that contains tasks | Confirmation dialog (plus "Undo" **[Should]**) |
| Permanently delete from trash, empty trash | Confirmation dialog. For a column, it states how many tasks will be deleted with it |
| Remove a member, change a member's role to Viewer, revoke a project invitation, transfer ownership, leave a project | Confirmation dialog |
| Archive all tasks in a column | Confirmation dialog stating how many tasks will be archived |
| Delete a project | Type the project name |
| Admin area: deactivate or delete a user, reset 2FA, revoke an invite link | Confirmation dialog |

Until the trash exists (§8.8), deleting a task, column or tag is permanent and always asks for confirmation, even for an empty column. Until then, deletion counts as destructive and is available in the browser only (§6.10). Permanent means the rows are physically deleted: the soft-delete columns and query filters exist from the start (§5.4) but are first used by the trash.

---

## 9. Real-time collaboration

### 9.1 Concurrent edits

- Saving fields of a task, column, tag or project that someone else changed since they were loaded is rejected (optimistic concurrency). The user sees the other change and chooses whether to reload or overwrite.
- Conflict detection covers every field that isn't a list: a task's title, description, priority and due date; a column's name, color and WIP limit; a tag's name and color; a project's name and description. It also covers the text of a checklist item, which can be edited like a field.
- Moves never cause a conflict: moving or reordering a task or column doesn't count as a change to its fields.
- Adding or removing tags, assignees, checklist items and attachments, ticking a checklist item done or not done, and reordering checklist items never cause a conflict. When two users add different tags at the same time, both are kept. Items are removed by their identity, so a user can only remove an item they have seen.
- **[Should]** If a task that's open in the detail dialog is changed by someone else, the dialog shows a notice (needs live updates, §9.2).
- Unsaved edits are never replaced silently.
- Concurrent moves never corrupt the order: the last move wins, and every user ends up with the same order.

### 9.2 Live updates [Should]

- Everyone with a project open sees changes immediately: tasks, columns, tags, members, roles and project settings. This includes changes made through the REST API and MCP, and the user's own changes made in another session (another tab or device, a script, or an agent).
- Moved cards glide from their old position to their new one.
- When another user moves a card to an off-screen position, the card glides towards its destination column until it leaves the screen. Another user's action never changes this user's scroll position.
- Animations are tied to the board's content, so scrolling during an animation doesn't break it.
- A card moved to an off-screen position is highlighted at its new position for a few seconds, so the user can find it when they scroll there.
- When many moves arrive at once (e.g. an agent moves 20 cards), cards beyond a small limit update in place without gliding, matching the grouped popup (§9.3).
- With reduced motion, cards jump straight to their new position and get the highlight.
- If someone deletes the card a user is dragging, the card disappears, the drag ends, and a popup says who deleted it.
- The navigation menu updates live when the user receives a project invitation, joins or is removed from a project, or when a project is renamed or deleted.
- When a user's permissions change, their UI adapts immediately. A removed user stops receiving the project's live updates at once and is taken off the board with a message. "At once" allows for a gap of a few milliseconds: changes committed between the removal and the moment the server takes the user's connections out of the project can still reach them. They had access a moment earlier, so this is accepted.
- When the connection is lost, the UI shows it. When the connection returns, the board is reloaded.

### 9.3 Change popups [Should]

- Short popups describe changes made by others, e.g. "John moved WEB-42 to Done" or "John (via Claude) created WEB-43". A user's own actions never produce popups, on any channel: John gets no popup for changes made by "John (via Claude)".
- Bursts are grouped, e.g. "John (via Claude) created 20 tasks".
- Shown only while the project is open. There is no notification history and no other notification channel.

### 9.4 Presence [Should]

- The board header shows avatars of the users currently viewing the project (one per user, even with several tabs open), updated live.

---

## 10. Logs

### 10.1 Project activity log

- Records every change in a project: actor (§5.3), time, action, target, and old and new values for field changes.
- **Descriptions are the exception:** for a change to a task's or project's description, the log records only that the description changed, not its old and new text. Descriptions can be long, and keeping every version would make the log large and keep deleted text around until retention removes it.
- Readable with ViewActivityLog (Owner, Admin): per project with filters (user, action type, date range), and per task as the task's history.
- The project's log opens over the board at `/p/{key}?activity`, from "Activity" in the options menu of the board header (§8.1) and of the project card (§13.8).
  - Entries are listed newest first and grouped by day, with each entry's time in the user's date format and clock (§13.3). Older entries load automatically while the list scrolls, and entries far out of view are unloaded, so a long log stays fast.
  - The action type filter offers groups of actions: Tasks, Columns, Members and invitations, Project, Tags, and Trash. The date range filter offers Any time, Today, Last 7 days, Last 30 days and a custom range of two dates, both days included, in the user's time zone. On phones the filters open in a sheet.
  - A task key in an entry opens the task (`?task=WEB-42`). The key of a deleted task is plain text.
- Entries are removed when their retention period ends (§10.3), and together with their project.
- Recording works from the first milestone that changes project data (§5.4).

### 10.2 System audit log

- Records:
  - every action that uses a system permission, except reading the audit log,
  - security events of all users: successful and failed sign-ins (attempts refused by rate limiting before the password is checked aren't recorded one by one), 2FA enrolment, removal and reset, use and regeneration of recovery codes, password changes and resets, token creation and revocation, OAuth authorizations and revocations **[Should]**,
  - account lifecycle: completion of first-run setup, registration (including the invite link used), and deletion of an account by its owner,
  - system role changes and settings changes,
  - use of the emergency command,
  - Super Admin access to projects they aren't a member of: one entry per request (§6.7), recording only that the project was accessed. The changes made during the access go to the project's activity log.
- Each entry contains time, actor and channel, IP address, user agent, action, target, and old and new values where relevant. Requests without a signed-in user (§5.3) have no actor; their IP address identifies the requester.
- Append-only: entries can't be edited or deleted through the app. They're removed only when their retention period ends (§10.3).
- Never contains project content (task titles, descriptions and the like). Only identifiers and project metadata (name, key), so ViewAuditLog can't be used to read project content.
- Shown in the admin area's Audit log section, with filters (user, action, date range).
- **Visibility.** Each entry records the system rank that its actor and its target user had **when the event happened**. A user with ViewAuditLog sees an entry only when both recorded ranks are at or below their own current rank: System Admins see entries about System Admins and Users, Super Admins see every entry. This is an exception to the rank rule in §6.7, which would otherwise hide entries about other System Admins.
  - Later promotions, demotions and deletions never change who can see an entry. For example, after a Super Admin is demoted to System Admin, the entries from their time as Super Admin stay hidden from System Admins, including from that user.
  - When an event changes a user's system role, the higher of the old and new rank is recorded. A Super Admin's demotion is therefore visible only to Super Admins.
  - When the target is a project (ManageAllProjects), the rank of the project's Owner at that moment is recorded (§6.7).
  - A missing actor or target user doesn't restrict visibility: a failed sign-in for an unknown username, for example, is visible to every user with ViewAuditLog. Neither does the system actor (background jobs, the emergency command).
- A user's own login history (§6.4) is read from the same data, without the rank rule. Entries refer to accounts by internal ID, never by username, so someone who later takes a freed username (§6.9) never sees the previous account's entries.

### 10.3 Log retention

- Two settings in the server configuration (environment variables, §4.2) control how long log entries are kept:

  | Setting | Default | Applies to |
  |---|---|---|
  | Audit log retention | 180 days | The system audit log, including login history (§6.4) |
  | Activity log retention | 365 days | The activity logs of all projects, including task history |

- Each is a number of days (at least 30) or "Keep forever". Entries older than the period are permanently deleted automatically.
- Only the server's operator can change them, by changing the configuration and restarting the app. No user can change them in the app, not even a Super Admin.
- When a period changes, the change is recorded in the audit log with the System actor, and the application log states how many entries will be deleted at the next cleanup.
- Task history, the activity log and the audit log viewer say how long entries are kept, so a short history isn't mistaken for missing data.
- What a task stores itself — created at and by, updated at, completed at — doesn't depend on the activity log and is never deleted by retention.

---

## 11. REST API

- Exposes all functionality of the app under `/api`. The web app uses it with the session cookie. Requests with a REST API token can use every operation except those restricted for that channel (§6.10) or excluded by the token's scope (§6.11).
- Authentication: session cookie (the web app) or a REST API token as `Authorization: Bearer <token>`. OAuth access tokens **[Nice]** (§6.13).
- Cookie-authenticated requests are protected against CSRF; bearer-token requests don't need it.
- Resource-oriented JSON with consistent naming. Filtering for lists.
- Projects and tasks can be referred to by their key (`WEB`, `WEB-42`) or by their internal ID; responses contain both. Everything else is referred to by internal ID.
- Lists that are small by nature return everything: columns, tags, members, project invitations, tokens, sessions, the user's projects and My tasks.
- Lists that grow without limit are paginated: the audit log, the activity log, task history, login history, task search, the full-task request below, and the admin lists of users and projects.
- Exception: the board endpoint returns the summaries of all of a project's tasks in one response, without pagination, because the board needs all of them at once (§14.5).
- A paginated request returns a project's tasks with their full content (complete description, checklist items, attachment information), with the same filters as the MCP search tools: assignee, tag, priority, due date, column, text and archived state (§12).
- Updates are partial: a request changes only the fields it contains.
- Optimistic concurrency is exposed to clients (a version field or ETag/If-Match). Sending the version is optional. When a client sends it, a conflicting change returns an appropriate error status; when it doesn't, the change is applied (last write wins). The web app always sends it.
- Requests for projects the caller can't view return 404, not 403, so their existence isn't revealed.
- Errors as Problem Details (§5.5).
- Published OpenAPI document and interactive API documentation.
- Rate limiting (§14.3).
- The API version is part of the path, within `/api` (e.g. `/api/v1/...`). A breaking change introduces a new version; the previous version keeps working for at least 6 months after its deprecation is announced. The rest of the versioning strategy is defined in the architecture document.

---

## 12. MCP server

- Endpoint `/mcp`, Streamable HTTP transport, official MCP C# SDK.
- Authentication: MCP-type personal access tokens (§6.11); OAuth **[Should]** (§6.12). Bearer tokens only, never cookies. The `Origin` header is validated.
- **Capabilities:** everything the REST API can do, except operations blocked for MCP (§6.10). Agents act with the permissions of the user they represent, limited by the scope of the token or OAuth connection (§6.11). There are no MCP-specific roles or permissions.
- **Agents are treated as easily misled.** An agent reads text written by other people, such as task descriptions, and may follow instructions hidden in it. Flowe therefore relies on limits the agent can't talk its way around: the browser-only categories (§6.10), the credential's scope (§6.11), rate limits (§14.3), the trash for deletions (§8.8), and the activity log, which shows every change made through the agent (§10.1).
- **Tools match the credential:** an agent sees only the tools its credential may use. A read-only credential sees only read-only tools.
- **Tools are designed for agents.** They offer the same capabilities as the REST API, but are not a one-to-one copy of its endpoints:
  - Tasks are referred to by task key (`WEB-42`) or ID; columns and tags by name or ID; projects by key (`WEB`) or ID; users by username, ID or `me`.
  - Search and list tools with filters (assignee, tag, priority, due date, column, text, archived state) and pagination.
  - Compact, readable results. Error messages tell the agent what to do differently.
  - Tool annotations (read-only, destructive, idempotent) are set correctly.
  - Read tools return a task's version; update tools accept it optionally (§11). Their descriptions tell agents to pass it when they rewrite text they've read, such as a description.
- Every action is attributed to the user and the MCP client (§5.3) and triggers live updates like any other change.
- Rate-limited per token and per user (§14.3).

---

## 13. User interface

### 13.1 Visual design

- Modern and clean: rounded corners, generous spacing, clear hierarchy, intuitive layout, subtle and purposeful motion.
- Light and dark theme. The default follows the system setting; users can override it (§13.3).
- Consistent design tokens. WCAG AA contrast in both themes. Color is never the only way information is shown (priorities, overdue dates, deleted items).
- Loading states (skeletons), empty states that point to the next action, and helpful error messages.
- **Rows that scroll sideways show that they do.** A row of cards or panels that scrolls sideways has back and forward arrow buttons beside its heading, each moving it by one item, disabled at its end and hidden while everything fits; it fades out on each side where items are hidden, and its scroll bar is visible. Touch screens have no arrows: the next item peeks in at the edge. Controls that scroll only on narrow screens, such as filter tabs, need neither. The board's columns follow the board's own design (§8.1, §13.5).

### 13.2 Header, navigation and footer

- **Position:** the header stays at the top of the window while the page scrolls. On phones it moves out of view while the page scrolls down, to leave the small screen to the page, and comes back as soon as the page scrolls up, at the top of the page, or when something in it gets keyboard focus.
- **Left:** the navigation menu button and the Flowe logo, which leads to the home page (§13.8). The menu button opens a panel with:
  - a "Filter projects" field that narrows the menu's invitations and projects by name or key, like the home page's filter field (§13.8); finding anything else is the command palette's job,
  - pending project invitations, with Accept and Decline (§7.4); the menu button shows how many are pending,
  - the projects the user is a member of, in alphabetical order with their favorites **[Should]** first (§13.8); each has a star that marks or unmarks it as a favorite,
  - "New project",
  - "My tasks" **[Should]** (§13.4).

  The panel slides in from the left below the header, on desktop and on phones alike, and fills the window's height, dimming the page beside it. The menu button opens and closes it, and is highlighted while it is open; a click on the dimmed page or Escape also closes it. Invitations and projects scroll when they don't fit; "New project" and "My tasks" stay fixed at the bottom edge.
- **Right:** a search field that opens the command palette **[Nice]** (§13.7), on phones a search button; then the user's avatar. The search field searches the whole app and shows the palette's keyboard shortcut, which sets it apart from the navigation menu's project filter. Until the command palette exists, the search field and the search button are hidden: a disabled field beside the menu's working filter would look like a fault. The avatar opens a menu with the user's name, Settings, Admin area (only with a system permission) and Sign out.
- **Footer:** every page, signed in or not, ends with a footer showing the running version and three links: "What's new" (the changelog), "Documentation" and "Source code". All three point into the source the Source code link points to, so an installation that links its own source also links its own changelog and documentation.
- **Source code:** required by the AGPL license. A link to the source code of the running version, shown in the footer of every page, including those reachable without signing in: sign-in, registration, setup and password reset (§4.3). Operators who modify Flowe can point it to their own source through configuration.

### 13.3 Settings

| Section | Contents |
|---|---|
| Profile | Display name; avatar (upload, crop, remove); username (read-only) |
| Security | Change password; enable or disable 2FA; recovery codes (remaining count, regenerate); active browser sessions, each of the others can be signed out (§6.4); login history; passkeys **[Nice]** |
| Access tokens | Personal access tokens (§6.11) and connected apps **[Should]** (§6.12), each with its scope; revoke one, or all at once |
| Appearance | Theme (System, Light, Dark); card density (Comfortable, Compact); reduce motion (System, On, Off) |
| Regional | Time zone, chosen from a searchable list (stored on the server; initially the zone the browser detects at registration or setup); date format (Dec 8, 2026; 8 Dec 2026; 8. 12. 2026; 12/8/2026; 2026-12-08); 12- or 24-hour time; first day of the week (Monday or Sunday) |
| Account | Delete account (§6.9); export my data **[Nice]** |

- The display name is saved with a Save button, and a new avatar when its crop is confirmed. Appearance and Regional settings apply as soon as they're chosen, without a Save button.
- Appearance settings belong to the device: each browser keeps its own, before and after signing in, and they never reach the server. Regional settings are kept on the server, so they follow the user to every device.
- **Card density:** Compact keeps a task card's content (§8.3), with less space around it and a one-line description preview, so more cards fit on the screen.
- **Starting values:** on a new device, the appearance settings start at System, Comfortable and System. The regional settings start with those of the browser's language at registration or setup: its time zone, the date format that matches its order of day, month and year, its 12- or 24-hour clock and its first day of the week, if that is Monday or Sunday. Where the browser doesn't tell, or its language starts weeks on another day, they are Dec 8, 2026, 24-hour time and Monday.
- **Dates in the current year** are written without the year, in every date format ("Dec 8", "8. 12.", "12-08"); dates in other years with it.

### 13.4 My tasks [Should]

- A page listing the tasks assigned to the user across all projects, grouped into Overdue, Due in the next 7 days, Later, and No due date. Tasks in a project's done column are excluded.
- Selecting a task opens it on its board.

### 13.5 Phones and touch

- One column per screen width, with swiping between columns. The next column peeks in at the screen's edge, which shows that the board scrolls sideways. A column comes to rest between its neighbours: the first column at the left edge, the done column at the right edge, and every other column in the centre, with a neighbour peeking in on each side. "Add column" follows the last column before the done column, and the two scroll as one: from the centred column, the board scrolls freely until the button is in view. Beside the done column, the button slides beneath the last column, which peeks in as any neighbour does, and swiping back from the done column comes to rest on that column, centred. Above the board, a row of column tabs, each with the column's name and task count, shows which column is in view; tapping a tab scrolls the board to its column. The done column's tab is the last one, in green.
- Cards are dragged with a long press anywhere on them, so dragging doesn't conflict with scrolling.
- No controls that only appear on hover. With a mouse, secondary controls of list items, such as remove buttons and drag handles (§8.3), may stay transparent until the item is hovered; they also appear while the item or the control has keyboard focus, and they always take up their space, so showing them never moves anything. On touch screens they are shown only where editing is chosen deliberately: in the tag and assignee sheets, and in the edit mode of the checklist and the attachments (§8.3).
- Touch targets are large enough.
- Dialogs become full-screen sheets. A question asked over another dialog, such as whether to discard unsaved changes (§8.3), is a short sheet that slides up from the bottom instead, and opening it closes the on-screen keyboard.

### 13.6 Accessibility

- Fully keyboard-operable, including moving tasks and columns.
- Semantic HTML, ARIA where needed, focus management in dialogs, screen-reader announcements for moves.
- Respects reduced motion.

### 13.7 Quality-of-life features [Nice]

- Command palette, opened from the header's search field (§13.2) or with Ctrl/⌘+K: jump to projects, tasks and people by name or task key, run common actions.
- Project icons: each project picks an icon instead of the placeholder (§7.1).
- Keyboard shortcuts with an overview (press `?`).
- Installable as a Progressive Web App.
- Export of the user's account data (profile, memberships, tasks they created or are assigned to) as JSON.

### 13.8 Home page

The page at `/` after signing in. From top to bottom:

- **Greeting:** "Welcome back," and the user's display name, with a line saying what is waiting: the number of pending project invitations and, with My tasks **[Should]** (§13.4), of tasks assigned to the user that are due this week. When nothing is waiting, the line shows the tagline "A little focus. A fresh idea. Let’s make something great." The "New project" button sits beside it (below it on phones).
- **Project invitations:** the user's pending invitations (§7.4), each with the project's icon, name and project tags, who invited the user and with which role, and Decline and Accept. Hidden when there are none.
- **Recent projects [Should]:** the four projects the user opened most recently, under "Pick up where you left off". Hidden when there are none. They replace the recently opened projects once planned for the navigation menu.
- **All projects:** every project the user is a member of, with their count, as project cards:
  - **Filter tabs:** All projects, Owned by me, Shared with me (projects owned by someone else) and Favorites **[Should]**.
  - **Filter field:** narrows the cards to projects whose name or key contains the text, ignoring case and accents.
  - **Sort:** Last edited (the default, most recent first) or Name.
  - An empty list says why it is empty: no projects yet, no favorites, or nothing matching.
  - A list view beside the grid is planned; it is added once it is designed.
- **Project card:** the project's icon in its color, its name, its owner ("You" for the user's own) and number of tasks, its project tags **[Should]**, when anything in it last changed, and the members viewing it right now **[Should]** (avatars and "N online", §9.4). The card opens the board. Its star marks the project as a favorite **[Should]**; its options button opens the project's options menu, with the same items as the board's options menu (§8.1).
  - Tags that don't fit on one line collapse into a "+N" chip; screen readers and the chip's tooltip name the hidden tags. As the card narrows, fewer tags are shown; the first tag shortens with an ellipsis when even it doesn't fit.
- **Favorites [Should]:** personal: each user stars their own. They make up the Favorites tab and come first in the navigation menu (§13.2). Leaving a project removes it from the user's favorites.
- **Layout:** cards have a minimum and a maximum width, so a row never stretches them; at most four fit in a row. The invitation and recent rows stay one row and scroll sideways (touch, trackpad, Shift and the mouse wheel, or moving the keyboard focus). A row that scrolls shows it: back and forward arrows beside its heading on devices with a mouse, a fade on each side where cards are hidden, and a visible scroll bar; on phones the next card peeks in at the edge. The page itself never scrolls sideways.

---

## 14. Non-functional requirements

### 14.1 Code quality

- C#: nullable reference types enabled, warnings treated as errors, .NET analyzers enabled, `.editorconfig` with formatting checked in CI, central package management.
- TypeScript: strict mode, no `any`, ESLint and Prettier checked in CI.
- Business rules live only in the Domain and Application layers (§5.2). Rich domain model: entities protect their own invariants (e.g. one Owner per project, rank rules).
- Small, focused use cases and components. No "god" services. Names follow the glossary (§3).
- Asynchronous code throughout, with cancellation tokens passed on.
- Comments explain why, not what.
- No secrets in the repository.
- Every source file starts with an SPDX license line: `SPDX-License-Identifier: AGPL-3.0-or-later`.

### 14.2 Testing

- **Unit tests:** domain rules and application use cases; frontend logic such as sorting and ordering keys.
- **Integration tests:** API endpoints against a real PostgreSQL database (e.g. Testcontainers), never an in-memory substitute.
- **Authorization tests:** for every operation, allowed and denied cases for every project role, system role, access channel (§6.10) and credential scope (§6.11), and the re-authentication rule (§6.4). Including: System Admins and Super Admins without 2FA enrolled are refused every system permission on every channel, and the tokens of any user who must have 2FA but hasn't enrolled are refused (§6.5). The expected outcomes come from rules written independently of the production code; the architecture document describes how the cases are generated rather than written one by one.
- **End-to-end tests** (e.g. Playwright) for key flows: setup, sign-in with 2FA, creating a project, creating and dragging a task, a live update between two browsers **[Should]**.
- **Architecture tests** for the layer rules (§5.1).
- All tests run in CI on every pull request and on every push to `main`.

### 14.3 Security

In addition to §6:

- Markdown is rendered without raw HTML, and the output is sanitized.
- Uploads are validated by content (not by file name) and size-limited. Images are re-encoded. Files are served with safe headers (`X-Content-Type-Options: nosniff`; non-image files as downloads).
- Security headers, including a Content Security Policy that allows no inline scripts and loads nothing from other sites. Inline styles are allowed. HSTS when served over HTTPS.
- Tokens, setup codes, invite links and reset links are generated with a cryptographically secure generator and stored only as hashes.
- Rate limiting:
  - Per IP address on sign-in, 2FA, password reset, registration and setup.
  - Per token on token-authenticated requests.
  - Per user, counted across all access channels, on expensive operations: board loads, search and My tasks queries, activity and audit log queries, file uploads, exports, creating tokens and invites, and bursts of write requests (e.g. an agent changing many tasks in quick succession). Switching channels never resets a limit.
  - Limits for normal work are generous enough that fast, repeated dragging and everyday agent work, such as changing 20 tasks in a row (§9.3), never hit them.
  - Exceeded limits return HTTP 429 with a `Retry-After` header. The UI shows a clear message. On the MCP endpoint, exceeded limits are returned as MCP errors the agent can read, stating how long to wait, not as HTTP errors.
  - All limits can be changed in the server configuration.
- **Expensive work is capped:** only a limited number of password checks, image conversions, OAuth client lookups and exports run at the same time, each with a short queue. When a queue is full, the request is refused with HTTP 503 and `Retry-After` (an MCP error on the MCP endpoint), so a burst can't exhaust the server's CPU or memory. The caps can be changed in the server configuration.
- **Quotas:** the project limit (§7.1) and the storage quota (§8.10) bound what one account can store.
- **HTTPS only, when configured:** when the public URL uses HTTPS, a request that reaches the app over plain HTTP is redirected to the public URL, so no password is ever entered over an unencrypted connection. By default, Docker Compose publishes the app's own port only on the local machine.
- **Least privilege in the database:** the app serves requests with a database account that can read and write data but can't change the database structure, disable the audit log's protection or change log retention. Migrations run with a separate account at startup (§4.2). An SQL injection or a bug therefore can't remove the audit log's protection.
- Dependencies are kept current; no packages with known vulnerabilities.

### 14.4 Dates and time zones

- Timestamps are stored in UTC (`timestamptz`) and shown in the user's time zone (§13.3).
- The REST API and MCP also use the time zone from the user's settings: timestamps are returned in ISO 8601 with the UTC offset, and input without an offset is read in that time zone.
- Due dates have a date and a time. The date picker preselects 23:59 in the user's time zone; the user can change it.
- A task is overdue when its due time is in the past and it isn't in the done column.

### 14.5 Performance and scale

Target for a single instance:

- up to a few hundred users and a few hundred projects,
- up to 5,000 tasks per project, not counting archived tasks (§8.9),
- a board with 500 tasks stays responsive while dragging.

A project can hold at most 10,000 tasks that aren't archived, including those in the trash (§5.5). The limit is set in the server configuration and is twice the target, so normal use never reaches it, while a runaway script or agent can't make board loads grow without bound. Creating or unarchiving a task beyond it is refused with a clear error.

**Board data**

- Opening a board loads a lightweight summary of every task on the board (archived tasks are excluded, §8.9): ID, task key, column, position, title, priority, due date, created at, updated at, tag and assignee IDs, a short plain-text description preview (§8.3), completed state and completed at, and counts (checklist progress, attachments).
- Full task details (complete description, checklist items, attachments, history) load only when a task is opened.
- Because the browser has every task's summary, sorting (§8.4) and filtering (§8.7) work without server requests (the only exception: matching the text filter against descriptions), and drags, auto-scrolling, keyboard moves and animations never need to load data.
- Live updates (§9.2) keep the summaries current. A task never appears in the wrong position and never goes missing.

**Rendering**

- Columns with more tasks than a threshold render only the visible cards (virtualization); shorter columns render every card. The architecture document defines the threshold, based on measurements.
- In virtualized columns, dragging to off-screen positions, auto-scrolling while dragging, keyboard moves, focus handling and all animations (§8.5, §9.2) work exactly as in short columns. Screen readers still get each card's position and the column's total count.
- Re-rendering is limited to what changed: moving a card re-renders only the affected columns, and a live update to one task re-renders only that card. The architecture document decides how (e.g. the React Compiler, targeted memoization); blanket manual memoization isn't required.

### 14.6 Operations

- Health check endpoint. Structured logs to standard output (container logs) with correlation IDs.
- A setting switches the logs from JSON, the default for log collectors, to one readable line of text per entry, for reading the container logs directly. Both formats include the correlation ID.
- No manual steps on first start or upgrade (§4.2).

### 14.7 Documentation

- `README.md`: what Flowe is, screenshots, its features, quick start, the demo and the license.
- `docs/self-hosting.md`: running Flowe for others — configuration, upgrading, HTTPS setup and which volumes to back up.
- `SECURITY.md`: how to report a vulnerability privately, and which versions receive fixes.
- `docs/architecture.md` and ADRs, kept current.
- `CONTRIBUTING.md`: a contributor guide — how to build, test and run the app, the coding conventions, and how changes are proposed and reviewed.
- `AGENTS.md`: instructions for AI coding agents working on the repository. It points to the contributor guide and the documents in `docs/` rather than repeating them.
- API reference through OpenAPI.
- `docs/api.md`: a guide for script and agent authors (authentication, conventions, errors, rate limits, MCP tools), including the API versioning and deprecation policy with a list of current deprecations.
- `CHANGELOG.md`: every release with its additions, changes, deprecations, removals, fixes and security fixes; breaking changes are marked.

---

## 15. Scope and priorities

### 15.1 Must-have

- **Kanban:** projects, columns, tasks with all fields, task keys, tags, priorities, the done column, manual ordering, personal sorting, drag and drop with the swing animation, confirmations, conflict detection (§9.1).
- **Users:** first-run setup, registration modes with invite links, sign-in, sessions and login history, 2FA with recovery codes and enforcement, account recovery, system roles and permissions, admin area, deactivation and deletion, system audit log, settings.
- **Projects:** project roles and permissions, rank rules, membership, ownership transfer, project deletion, project activity log and task history (§10.1).
- **REST API** with REST API tokens.
- **MCP server** with MCP tokens.
- **UI:** header and navigation with project search, footer, home page with all projects and project invitations (§13.8), project color, light and dark theme, phone layout, accessibility.
- Everything listed in §5.4.

### 15.2 Should-have

- Live updates, change popups and presence, including "N online" on project cards (§9.2–9.4, §13.8)
- Favorites, recent projects and project tags (§13.8, §7.1)
- OAuth 2.1 for MCP, with connected apps (§6.12)
- Trash and undo (§8.8)
- Archive (§8.9)
- Board filters (§8.7)
- My tasks, with the tasks due this week on the home page (§13.4, §13.8)
- WIP limits (§8.2)

### 15.3 Nice-to-have

- Reset requests from the sign-in page, passkeys, OAuth for the REST API, service accounts (§6.13)
- Custom project roles (§7.5)
- Command palette, project icons, keyboard shortcuts, PWA, data export (§13.7)
- Task keys in Markdown rendered as links (§8.3)
- Checklists and attachments (§8.10)

### 15.4 Out of scope

- Email of any kind.
- Notifications beyond the live change popups: no notification center, push or email notifications.
- Task comments.
- Guest or anonymous access.
- External identity providers and social sign-in.
- Languages other than English.
- Running more than one app instance.
- Native mobile apps.
- Sending drag positions to other users while dragging.

---

## 16. Delivery

### 16.1 Rules

- Every increment is a vertical slice (§2.3) and meets the definition of done (§2.5).
- Each milestone ends with a review of the running app.
- Once the MCP server exists, every new feature includes its MCP tools in the same slice.

### 16.2 First presentable milestone

The first demo must show, running with `docker compose up`:

- first-run setup and sign-in,
- the home page with all projects (§13.8),
- creating a project, with its color,
- creating, renaming, reordering and deleting columns, and the done column with "Completed at" (§8.2),
- creating and editing tasks with title, Markdown description, priority and due date, each task showing its task key,
- moving tasks within and between columns by drag and drop, with the swing animation,
- light and dark theme, desktop and phone layout.

### 16.3 Suggested order

This order is a suggestion. §15 defines the scope; the architecture document may adjust the order.

1. **Architecture:** architecture document and ADRs (§2.1), reviewed and accepted.
2. **Skeleton:** solution structure, CI, Docker Compose, database and migrations, setup page with setup code, sign-in and sign-out, app shell with header and themes, OpenAPI client generation, test infrastructure, actor context, domain events, audit recording. (2FA arrives with step 8. Until then, setup has no 2FA enrolment, no 2FA requirement (§6.5) is enforced, and re-authentication (§6.4), from step 4 on, always asks for the password.)
3. **First demo:** §16.2.
4. **Teams:** invite links and registration modes (with a minimal admin area: only its Invites section, and the system roles and the ManageInvites permission it needs), re-authentication with the password (§6.4; invite links, ownership transfer and project deletion need it), project invitations and membership, project roles and rank rules, assignees, ownership transfer, project settings and deletion, navigation menu with search.
5. **Full board:** tags, project tags, favorites and recent projects, personal sorting, complete task detail dialog with task history, project activity log, conflict detection, confirmations, trash and undo.
6. **Live:** live updates, glide animations, change popups, presence.
7. **Tokens and MCP:** personal access tokens with scopes, REST token authentication, channel restrictions, MCP server and tools.
8. **Security and administration:** 2FA, recovery codes, 2FA enforcement, re-authentication with a 2FA code, reset links, emergency command, sessions and login history, the rest of the admin area, the remaining system permissions, deactivation and deletion, audit log viewer, log retention and its cleanup, remaining settings.
9. **OAuth for MCP.**
10. **Remaining should-haves:** archive, board filters, My tasks, WIP limits.
11. **Nice-to-haves** (§15.3).
