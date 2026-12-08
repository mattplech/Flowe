# AGENTS.md

Instructions for AI coding agents working on the Flowe repository. Human contributors follow [CONTRIBUTING.md](CONTRIBUTING.md); agents follow it too, plus the rules below.

## Current state

Delivery steps 2, the skeleton, and 3, the first demo ([Delivery plan](docs/architecture.md#31-delivery-plan)), are complete: projects, the home page, the board, its columns, tasks with their dialogs, and drag and drop. Step 4, teams, is under way: its navigation menu is done.

- **Done: structure and startup.** Six projects with their references, analyzers and banned APIs; central package management; Docker, Compose, CI, CodeQL and Dependabot; database startup with the owner and runtime roles ([ADR 0032](docs/adr/0032-runtime-database-role-named-after-the-database.md)); the development-password check ([ADR 0033](docs/adr/0033-development-database-passwords-only-for-local-use.md)); `/health`.
- **Done: the application core.** Requests and handlers with policies; the pipeline (logging → rate limiting → authorization → validation → transaction); the error catalog; actor and request context; the unit of work with domain events, row locks and the lock-order check; the audit and activity log recorders; the job scheduler with the credential cleanup job.
- **Done: the transport protections** ([ADR 0040](docs/adr/0040-transport-protections-behind-a-trusted-proxy.md)): forwarded headers believed only from `FLOWE_TRUSTED_PROXIES`, with an hourly warning about proxies that aren't listed; the 308 redirect to an HTTPS public URL; HSTS; host-name filtering; the startup warning about a plain-HTTP public URL. `/health` is exempt from the redirect and the filter. Caddy runs from `docker-compose.https.yml` at a fixed address.
- **Done: setup and sign-in.** The setup code in the log and the setup page; sign-in and sign-out with server-side sessions, CSRF protection, the per-IP limit, the per-user write limit and the cap on password hashing; the password strength estimate (zxcvbn), with a strength meter on the setup page.
- **Done: the web app in the Figma design.** Design tokens named after the design's variables, with the design's light and dark modes ([ADR 0037](docs/adr/0037-design-tokens-follow-the-figma-design.md), [ADR 0038](docs/adr/0038-dark-theme-in-the-figma-design.md)); shared components in `web/src/shared/ui` (buttons, icon buttons, fields, select, filter tabs, tags with "+N" fitting, avatars, logo, icons); the app shell with header, user menu and footer (version, What's new, Documentation, Source code, served by the system status endpoint); setup and sign-in pages derived from the design's components; the typed API client; the Content Security Policy.
- **Done: the home page's layout** (§13.8) in `web/src/features/projects`: greeting, invitation and recent rows (hidden while empty, scrolling sideways), and "All projects" with filter tabs, filter field, sort and the card grid (at most four columns, cards between a minimum and a maximum width). It gets its data as props; `HomePage` supplies the user's projects from the API. The page widens with the window up to 1760 px of content, beyond the design's 1440 px frame.
- **Done: tests.** Domain, Application, architecture and integration tests; the authorization rule tables and the operation declaration table; Vitest, including the token contrast test, tag fitting, project filtering and the home page; Playwright for setup, sign-in and accessibility on six browser, device and theme combinations, failing on any Content Security Policy violation.
- **Done: projects** (step 3): the `Project` and `Column` aggregates with project roles as rows, project keys generated from the name and never reused, the project limit, ordering keys (`OrderKey`, checked against `tests/shared/order-keys.json`), the activity log's project reference and each project's last change time ([ADR 0042](docs/adr/0042-project-last-change-time-in-its-own-row.md)); the endpoints to list one's projects, create a project and check a key, with timestamps in the user's time zone; the create-project dialog with the Markdown editor (toolbar, shortcuts, preview, the phone's toolbar above the keyboard) and the color picker in `web/src/shared/ui`.
- **Done: the board and columns** (step 3): project requests (`IProjectRequest` with a `ProjectLocator`), whose project access is resolved from the membership's role, with 404 for projects the user can't view and 403 for a missing permission; the permission table in the authorization rule tests. Column colors; `ProjectColumns` for "Column N", the column limit, unique names and placement before the done column; the done column always green, last and undeletable. The board endpoint and the column endpoints (add, rename and recolor with `version` and `concurrency.conflict`, move, delete, which is destructive and browser-only until the trash). The board page in `web/src/features/board` with the pinned, collapsible done column, the column menu, "Add column", the delete confirmation and the phone's column tabs; renaming by double-clicking a column's name; the board filling the window (`data-fills-viewport` on the page, sized by the app shell); project cards and new projects open the board.
- **Done: tasks and their dialogs** (step 3): the `TaskItem` aggregate with task keys (`TaskKey`), numbers from the project's task counter, the task limit (`FLOWE_MAX_TASKS_PER_PROJECT`), placement at the top of a column, the description preview, "Completed at" for tasks created in the done column, and soft-delete marks with the `SoftDelete` query filter on tasks and columns (unused until the trash). Task requests name the task by key or ID (`ProjectLocator.ForTask`, `TaskLocator`). The endpoints to create, read, edit (`PatchValue<T>` for clearing the due date, `version` and `concurrency.conflict`) and delete tasks (destructive and browser-only until the trash); the board's task summaries and real task counts. In the web app: the priority palette and `PriorityIcon`, `DueDate`, `DateTimeField` and `ActionMenu` in `web/src/shared/ui`; task cards and "New task" (every column but the done column) in `web/src/features/board`; the create-task and task detail dialogs in `web/src/features/task-detail`, with `?task=WEB-42` in the address, view and edit mode, the options menu, the delete confirmation and "Discard" or "Keep editing" for unsaved changes, also on the browser's back button.
- **Done: the drag-and-drop prototype** in [prototypes/dnd/](prototypes/dnd/README.md), measured on the desktop and on a phone. [ADR 0039](docs/adr/0039-drag-and-drop-settled-by-the-prototype.md) records the outcome: `@dnd-kit/core`, columns that position their cards absolutely, a threshold of 50 cards, dragging by the whole card and swinging from the grab point.
- **Done: drag and drop** (step 3), built on the prototype in `web/src/features/board/dnd`: cards dragged by the whole card with the mouse, a long press or the keyboard, the swing overlay, data-driven targets, auto-scrolling, the board's own announcements, columns that lay their cards out absolutely and virtualize above 50 cards; columns dragged by their header. Moves are optimistic, queued per board and rolled back with a message. On the server, `MoveTask` (`POST /tasks/{task}/move`) with `TaskPlacement` (after → before → bottom, rebalancing a column whose keys grow too long), "Completed at" on entering and leaving the done column, `task.moved` in the activity log, and both columns locked in ID order before the task. The ordering keys have a TypeScript port in `web/src/shared/lib/orderKeys.ts`, checked against `tests/shared/order-keys.json`.
- **Done: the navigation menu** (step 4, §13.2) in `web/src/features/projects/NavigationMenu.tsx`: the header's menu button opens a panel that slides in from the left below the header, with "Filter projects", the user's projects (favorites first, each group by name, the project open on the board marked with `aria-current`) and "New project"; "My tasks" stays hidden until step 10. The menu button, Escape (after one that clears the filter), a click outside it and choosing a project close it. While it is open, the app shell makes the page and the footer inert and keeps the header in view; the panel is made the first time it opens.
- `Flowe.Mcp` contains no code yet.

### Waiting for later steps

Controls of the design whose features come later are shown but disabled, or hidden, until then:

- **Step 4:** project invitations in the navigation menu, with their number on its menu button; project invitations and the project card's options button (disabled now, with the same items as the board's options menu) on the home page; on the board, the member avatars, Invite, the options menu with Project details and Project settings, and the project's icon and name as the button that opens Project details; assignees on task cards and in the task dialogs.
- **Step 5:** project tags, favorites and recent projects; the stars of the board and the navigation menu (disabled now) and the columns' sort menus; Reload and Overwrite for conflicts; tags on task cards and in the task dialogs, and the task's history.
- **Step 6:** "N online" on project cards, "Live" and presence on the board, and the navigation menu's live updates. **Step 8:** a Super Admin's access to projects they aren't a member of (`AccessProjectContent`). **Step 10:** "tasks due this week" in the greeting and the navigation menu's "My tasks" (hidden now), with My tasks; board filters and WIP limits.
- **Nice-to-haves:** the command palette with the header's search field (hidden until then, §13.2), project icons, and the list view of "All projects" once it is designed; checklists and attachments on task cards and in the task dialogs.

## Where things are

| Question | Document |
|---|---|
| What must Flowe do? | [docs/requirements.md](docs/requirements.md) — numbered sections, referred to as `§` + number |
| How is it built? | [docs/architecture.md](docs/architecture.md) |
| Why was it built this way? | [docs/adr/](docs/adr/README.md) — one Architecture Decision Record per decision, with an index |
| How do I build, test and run it? | [CONTRIBUTING.md](CONTRIBUTING.md) |

Each document has a table of contents. Read the sections your task touches rather than whole documents.

## Rules

1. **Don't guess.** When a requirement is unclear, missing or contradictory, stop and ask the person you're working with. Never fill the gap with an assumption in code (§2.2).
2. **Build only what is described.** A feature, endpoint, setting, permission or dependency that the requirements don't describe is proposed first. It is built only once it has been agreed and written into the requirements (§2.2).
3. **Record decisions in the same change.**
   - Requirement changes go into `docs/requirements.md`.
   - Design decisions go into an ADR; the format and statuses are in the [ADR index](docs/adr/README.md). Accepted ADRs aren't rewritten; every change to one is dated in its header ([Changing an accepted ADR](docs/adr/README.md#changing-an-accepted-adr)):
     - a correction that leaves the decision as it was is made in place, with a dated **Revised** line;
     - a decision replaced in part gets a new ADR, and the old one stays Accepted with a dated **Revised** line that names the replaced part and links the new ADR;
     - a decision replaced as a whole gets a new ADR, and the old one becomes `Superseded by NNNN (date)`.
   - A Proposed ADR is edited in place, so that it reads as if it were new: no revision notes in the header, no "earlier version" wording. A dropped option becomes an alternative with the reason it lost.
4. **Follow the process:** vertical slices (§2.3), the delivery order (§16.3 and the architecture's [Delivery plan](docs/architecture.md#31-delivery-plan)), and the definition of done (§2.5).
5. **Respect the layers** ([Solution structure](docs/architecture.md#2-solution-structure)):
   - `Flowe.Api` and `Flowe.Mcp` use only `Flowe.Application`;
   - Application never references EF Core, ASP.NET Core or Infrastructure;
   - Domain references nothing.
6. **Every new operation** ([Authorization](docs/architecture.md#6-authorization)):
   - declares its authorization kind on the request, and its policy on the handler: permission, operation category and, where §6.4 lists it, re-authentication;
   - gets a row in the architecture document's operation table and in the authorization tests' declaration table, plus a request factory, so the generated authorization tests cover it ([Testing strategy](docs/architecture.md#25-testing-strategy));
   - once the MCP server exists, also gets an MCP tool, or an entry on the reviewed exemption list.
7. **Follow the conventions** in [Code quality and conventions](docs/architecture.md#27-code-quality-and-conventions). In particular:
   - names come from the glossary (§3), e.g. "task key"; the one exception is the C# type `TaskItem`;
   - the current time comes from `TimeProvider`, never from the system clock;
   - SQL only through EF, or raw SQL with parameters (`FromSql`, `ExecuteSql`), never built from strings;
   - commands take row locks through repository methods, in the lock order of [Concurrency](docs/architecture.md#9-concurrency);
   - every source file starts with `SPDX-License-Identifier: AGPL-3.0-or-later`;
   - no secrets in the repository.
8. **Verify before you finish.** Run what CI runs for the parts you changed ([Building and testing](CONTRIBUTING.md#building-and-testing)): `dotnet format Flowe.slnx --verify-no-changes`, `dotnet build Flowe.slnx` and `dotnet test --solution Flowe.slnx` for the backend; `npm run lint`, `npm run format:check`, `npm run typecheck`, `npm test` and `npm run build` in `web/` for the web app. `scripts/check.sh` (`scripts\check.cmd` on Windows) runs all of it, the end-to-end tests on a stack of their own included ([Checking a change before committing](CONTRIBUTING.md#checking-a-change-before-committing)). Regenerate and commit the [generated files](CONTRIBUTING.md#generated-files) your change affects. Never weaken an analyzer, lint rule or test to make a change pass; if a rule seems wrong, ask.

## Writing documentation

- **Write for a general audience:** contributors, reviewers and operators. Describe the project; don't address a particular person or agent.
- **Record what was decided and why,** not who decided it.
- **Notation:** `§` + number refers only to `docs/requirements.md`. Architecture sections are linked by name, ADRs by number.
- **Keep documents in step with the code.** Documentation that matches the change is part of the definition of done (§2.5).
