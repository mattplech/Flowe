# Changelog

Every release of Flowe is listed here. The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/), and releases are numbered with [Semantic Versioning](https://semver.org/). Breaking changes are marked **Breaking**.

## [Unreleased]

### Added

- The project skeleton: the .NET solution with its layers, the React web app, a Docker image and Compose file, CI on GitHub Actions, and unit, architecture, integration and end-to-end tests.
- The app migrates its database at startup and serves requests with a database role that can't change the schema.
- A health endpoint, `/health`, and the `flowe healthcheck` command that Compose uses.
- First-run setup: until the first account exists, the app writes a one-time setup code to its log, and the setup page creates the first user as Super Admin with it.
- Signing in and out with a username and password. Sessions last 30 days and are kept on the server; expired ones are deleted every hour.
- The app shell: a header with the user menu (name, Source code, Sign out), and a light and a dark theme that follow the system.
- A "Source code" link to the source of the running version, as the AGPL requires: in the user menu and on the setup and sign-in pages. `FLOWE_SOURCE_URL` points it elsewhere for modified installations.
- The audit log records setup and every sign-in, successful or not.
- The REST API's first endpoints, used by the web app: system status, setup, sign-in, the current session and sign-out. Errors are Problem Details with stable codes, listed in the OpenAPI document.
- The API guide, [docs/api.md](docs/api.md), with the versioning and deprecation policy.
- Settings for the new limits: `FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE`, `FLOWE_RATE_LIMIT_WRITES_BURST`, `FLOWE_RATE_LIMIT_WRITES_PER_SECOND`, `FLOWE_WORK_LIMIT_PASSWORD_HASHING` and `FLOWE_WORK_QUEUE_PASSWORD_HASHING`.
- ASP.NET Core Data Protection keeps its keys in the keys volume (`flowe-keys`), so they survive a new container.
- `FLOWE_LOG_FORMAT=text` writes the logs as readable lines instead of JSON, for reading `docker compose logs` directly.

### Security

- The app refuses to start with the published development password of the database owner unless its public URL (`FLOWE_PUBLIC_BASE_URL`, new) is a local address.
- The PostgreSQL superuser can sign in only from inside the database container, never over the network.
- Passwords need 12–128 characters, must not contain the username, and must not be easy to guess: an offline estimate (zxcvbn) refuses common passwords and their variants, dictionary words, keyboard patterns and passwords built from the username or display name. `FLOWE_PASSWORD_MIN_STRENGTH` sets how strong it must be (2, 3 or 4; default 3). The setup page shows the strength while the password is typed.
- Failed sign-ins give one generic error, and an unknown username takes as long to check as a known one.
- Requests that change something must come from Flowe's own pages and, when signed in, carry the session's CSRF token.
- Signing in and setup are limited per IP address; changes are limited per user; password checks running at once are capped.
- Security headers on every response, including a Content Security Policy that allows no inline scripts and nothing from other sites.
- The audit log can't be changed or emptied, not even by the database role that serves requests.
