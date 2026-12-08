# Changelog

Every release of Flowe is listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and releases are numbered with [Semantic Versioning](https://semver.org/). Breaking changes are marked **Breaking**.

## [Unreleased]

### Added

- The project skeleton: the .NET solution with its layers, the React web app, a Docker image and Compose file, CI on GitHub Actions, and unit, architecture, integration and end-to-end tests.
- The app migrates its database at startup and serves requests with a database role that can't change the schema.
- A health endpoint, `/health`, and the `flowe healthcheck` command that Compose uses.
- First-run setup: until the first account exists, the app writes a one-time setup code to its log, and the setup page creates the first user as Super Admin with it. The setup code field capitalizes letters and adds the hyphens while the code is typed or pasted.
- Password fields on the setup and sign-in pages have a button that shows the typed password.
- Signing in and out with a username and password. Sessions last 30 days and are kept on the server; expired ones are deleted every hour.
- The app shell in the new visual design: a header with the new Flowe logo, the navigation menu button and the user menu (name, Source code, Sign out), which stays at the top of the window while the page scrolls, and on phones moves out of view while scrolling down and comes back when scrolling up; a footer on every page with the running version and links to What's new, Documentation and Source code; and a light and a dark theme that follow the system.
- The home page: a greeting, project invitations, recent projects and all projects (filter tabs, filter field, sort, project cards with tags that collapse into "+N"). Rows that scroll sideways show arrows, a fade where cards are hidden and a visible scroll bar. The page widens with the browser window on large screens.
- The navigation menu: the menu button at the left of the header opens a panel below it, over the dimmed page, with a "Filter projects" field and the user's projects by name, each with its key and the one open on the board marked. A project opens its board; "New project" opens the new project dialog. The menu button, Escape, or a click beside the panel closes it.
- Projects: "New project" on the home page creates a project with a name, a project key, a Markdown description and a color. The key is suggested from the name and checked while it is typed; keys are never reused, not even after a project is deleted. A new project starts with the columns To Do, In Progress and Done. All projects lists the user's projects, by when anything in them last changed or by name.
- Boards: a project card opens the project's board at `/p/{key}`, and a new project opens its board at once. The board shows the project and its columns side by side; the done column is pinned to the right edge and can be collapsed into a strip, which the browser remembers. "Add column" adds a column named "Column N" before the done column. The column menu renames a column in its header (with a mouse, double-clicking the name does too), changes its color, moves it left or right, and deletes it after a confirmation. The done column is always green and last, and can't be deleted. The board fills the window, so its columns never scroll away with the page. On phones one column fills the screen with its neighbours peeking in, columns between others come to rest in the centre, and tabs above the board switch between them and add columns. "Add column" follows the last column and slides beneath it beside the done column. The project's description isn't shown on the board; it will be in Project details.
- Columns have a color: To Do starts blue, In Progress amber, added columns slate.
- Tasks: "New task" under the header of every column but the done column opens a dialog with the title, a Markdown description, the priority (Low, Normal, High or Critical) and a due date with its time; the task goes to the top of the column and gets its task key, such as `WEB-42`. Cards show the priority as signal bars, the task key, when the task last changed, the title, a preview of the description and the due date, highlighted when it is due within 24 hours or overdue, and showing how long is left when the pointer rests on it; cards in the done column are compact and say when the task was completed. A card opens the task in a dialog whose address, such as `/p/WEB?task=WEB-42`, can be shared. "Edit" in its options menu turns the fields into a form saved with "Save"; leaving it with unsaved changes, even with the browser's back button, asks first. "Delete task" deletes a task after a confirmation. On phones both dialogs are full-screen sheets, and the question about unsaved changes slides up from the bottom, closing the keyboard.
- Drag and drop on the board: cards are dragged within and between columns with the mouse, with a long press on touch screens, or with the keyboard (Space to pick up, the arrow keys to move, Space to drop, Escape to cancel), and each place is announced to screen readers. A dragged card swings with its movement from where it was held, and the other cards make room. A move shows at once and is undone with a message if it can't be saved. Moving a task into the done column completes it, and moving it out reopens it. Columns are dragged by their header; the done column stays last. Columns with more than 50 cards show only the cards in view, so long columns stay smooth.
- The REST API moves tasks: `POST /api/v1/tasks/{task}/move` puts a task after or before another task of a column, or at its bottom.
- The REST API's task endpoints: creating, reading, editing and deleting tasks, addressed by task key or ID, and every task's summary on the board. A due date sent without an offset is read in the user's time zone; `"dueAt": null` clears it. Deleting a task is permanent and available in the browser only, until deleted items go to the trash.
- `FLOWE_MAX_TASKS_PER_PROJECT` (default 10,000) limits how many tasks a project holds.
- The REST API's board and column endpoints: opening a board, and adding, renaming, recoloring, moving and deleting columns, which deletes its tasks too. An edit sent with an outdated `version` is refused with `concurrency.conflict`, which carries the current state. Deleting a column is permanent and available in the browser only, until deleted items go to the trash.
- `FLOWE_RATE_LIMIT_BOARD_LOADS_PER_MINUTE` (default 60) limits how often a user opens boards.
- The REST API's project endpoints: listing one's projects, creating a project and checking a project key. Times are given in the user's time zone, with its offset.
- Settings for the project limits: `FLOWE_MAX_OWNED_PROJECTS_PER_USER` (default 100), `FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_MINUTE` (30) and `FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_DAY` (300).
- A "Source code" link to the source of the running version, as the AGPL requires: in the user menu and in the footer of every page. `FLOWE_SOURCE_URL` points it elsewhere for modified installations; the What's new and Documentation links follow it.
- The audit log records setup and every sign-in, successful or not.
- The REST API's first endpoints, used by the web app: system status, setup, sign-in, the current session and sign-out. Errors are Problem Details with stable codes, listed in the OpenAPI document.
- The API guide, [docs/api.md](docs/api.md), with the versioning and deprecation policy.
- Settings for the new limits: `FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE`, `FLOWE_RATE_LIMIT_WRITES_BURST`, `FLOWE_RATE_LIMIT_WRITES_PER_SECOND`, `FLOWE_WORK_LIMIT_PASSWORD_HASHING` and `FLOWE_WORK_QUEUE_PASSWORD_HASHING`.
- ASP.NET Core Data Protection keeps its keys in the keys volume (`flowe-keys`), so they survive a new container.
- `FLOWE_LOG_FORMAT=text` writes the logs as readable lines instead of JSON, for reading `docker compose logs` directly.
- HTTPS with the included Caddy service, which obtains a certificate automatically: `docker-compose.https.yml`, enabled with `COMPOSE_FILE` in `.env` (see the README).
- `FLOWE_TRUSTED_PROXIES` lists the reverse proxies whose `X-Forwarded-For` and `X-Forwarded-Proto` headers Flowe believes.

### Security

- The app refuses to start with the published development password of the database owner unless its public URL (`FLOWE_PUBLIC_BASE_URL`, new) is a local address.
- The PostgreSQL superuser can sign in only from inside the database container, never over the network.
- Passwords need 12–128 characters, must not contain the username, and must not be easy to guess: an offline estimate (zxcvbn) refuses common passwords and their variants, dictionary words, keyboard patterns and passwords built from the username or display name. `FLOWE_PASSWORD_MIN_STRENGTH` sets how strong it must be (2, 3 or 4; default 3). The setup page shows the strength while the password is typed.
- Failed sign-ins give one generic error, and an unknown username takes as long to check as a known one.
- Requests that change something must come from Flowe's own pages and, when signed in, carry the session's CSRF token.
- Signing in and setup are limited per IP address; changes are limited per user; password checks running at once are capped.
- Security headers on every response, including a Content Security Policy that allows no inline scripts and nothing from other sites.
- The audit log can't be changed or emptied, not even by the database role that serves requests.
- Forwarded client addresses and HTTPS are believed only from the proxies in `FLOWE_TRUSTED_PROXIES`, so nobody can pose as another address to get around the per-IP limits. A forwarded header from anyone else is ignored, and the log warns about it at most once an hour.
- When the public URL is HTTPS, plain-HTTP requests are redirected to it with 308 before any page loads, and HTTPS responses tell browsers to use only HTTPS for a year (HSTS).
- Requests for any host name but the public URL's are refused, which stops DNS rebinding; `/health` answers under any name.
- The app warns at startup when its public URL is plain HTTP on an address other machines use.
