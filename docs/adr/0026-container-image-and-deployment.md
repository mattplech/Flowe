# 0026. Container image and deployment

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Revised:** 2026-11-24 (the Compose service that runs Flowe is named `flowe`; losing the keys volume signs nobody out, because sessions are stored in the database, ADR 0010)
- **Revised:** 2026-11-30 (HTTPS and the reverse proxy: Caddy moved from the `https` profile into a second Compose file, `docker-compose.https.yml`, and forwarded headers are believed only from the addresses in `FLOWE_TRUSTED_PROXIES`, with Caddy at a fixed address, rather than from the whole Compose network; ADR 0040 records that decision)
- **Revised:** 2026-12-11 (correction: the instructions for operators moved from the README to [docs/self-hosting.md](../self-hosting.md); the advice on database passwords and on `FLOWE_HTTP_BIND`, the volumes to back up and, later, major PostgreSQL upgrades are there)
- **Related:** requirements §2.3, §4.2, §6.2, §6.6, §13.2, §14.3, §14.6 · architecture: [Deployment and operations](../architecture.md#28-deployment-and-operations), [Resource estimates](../architecture.md#29-resource-estimates) · ADR 0005, ADR 0028

## Context

- One image, built by a multi-stage Dockerfile from frontend and backend.
- Compose runs the app and PostgreSQL with named volumes for the database, files and Data Protection keys.
- Configuration comes from environment variables documented in `.env.example`.
- There is an optional Caddy profile for HTTPS, and the app works behind a reverse proxy.
- Migrations need no manual steps.
- `docker compose up` on a clean machine starts a working app (§2.3, §4.2).
- The emergency command runs inside the container (§6.6).
- When the public URL is HTTPS, no password may be entered over plain HTTP (§14.3).
- The "Source code" link must point to the exact version that runs (AGPL, ADR 0028).

Two details of Docker matter for security. Ports published by Compose bypass host firewalls such as `ufw`, so a published port is reachable from the network whatever the firewall says. And a build argument can't be filled in automatically by `docker compose up`, so a commit passed that way would be missing in exactly the default setup.

## Decision

- **Dockerfile stages:**
  1. `node:26` (pinned by digest): `npm ci`, `npm run build`.
  2. `mcr.microsoft.com/dotnet/sdk:10.0`: restore with project files copied first for caching; copy the frontend build into `wwwroot`; `dotnet publish` with build-time OpenAPI generation off. The `.git` directory is copied into this stage, so the SDK records the commit in the app's version information. It never reaches the runtime image.
  3. `mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra`: no shell, non-root, and ICU and tzdata included for time zones.
- **Executable and paths:**
  - The executable is named `flowe` and is on `PATH`; port 8080.
  - `/data/files` and `/data/keys` are created in the build stage, owned by the app user.
  - The image has no shell, so the health check and the emergency command are subcommands of the same executable: `flowe healthcheck` and `flowe emergency-reset --username <name>`.
- **Compose:**
  - `flowe` is built from the repository and waits for a healthy `db`. Its port is published as `${FLOWE_HTTP_BIND:-127.0.0.1}:${FLOWE_HTTP_PORT:-8080}:8080`, so by default only the machine itself can reach it.
  - `db` is `postgres:18`, with its volume at `/var/lib/postgresql` (the mount point changed in PostgreSQL 18) and its port not published. `POSTGRES_USER` is the superuser, whose password (`FLOWE_DB_SUPERUSER_PASSWORD`) only this container receives. A script in `deploy/postgres-init/` runs on first initialization and creates the owner role `flowe`, not a superuser, with the `flowe` database. The app creates its runtime role itself (ADR 0005).
  - `caddy` (profile `https`) handles automatic TLS for `FLOWE_DOMAIN` and reaches the app over the Compose network.
  - Volumes: `flowe-db`, `flowe-files`, `flowe-keys`, plus Caddy's.
- **Defaults:** every variable has a default that works for `http://localhost:8080`, so `docker compose up` needs no `.env`. That includes a development database password, usable only inside the Compose network. The self-hosting guide ([docs/self-hosting.md](../self-hosting.md)) tells production users to set their own, and explains `FLOWE_HTTP_BIND=0.0.0.0` and its risk for setups without Caddy.
- **Startup:** the app connects as the owner with retries and backoff, applies EF migrations (EF's migration lock makes this safe), sets up the runtime role and writes the log retention periods, then reconnects as the runtime role. It then enters setup mode if needed, starts jobs, and only then serves requests.
- **HTTPS redirect:** when the public URL is HTTPS, a request that arrived over plain HTTP, directly or through a trusted proxy, is redirected to the public URL (308). HSTS applies to HTTPS responses.
- **Reverse proxy:** forwarded headers are trusted only from configured networks (the Compose network for the Caddy profile). A request with `X-Forwarded-For` from anywhere else causes a warning in the log, at most once an hour, because it usually means a proxy that isn't configured as trusted.
- **Logs:** Serilog compact JSON on standard output with W3C trace IDs; secrets and bodies are never logged.
- **Upgrade:** `git pull && docker compose up -d --build`.
- **Source code link:** points to the commit the SDK recorded. Without `.git` (a build from a source archive), it points to the release tag of the app's version, and the app logs a warning.
- **Health check:** `flowe healthcheck` calls `http://localhost:8080/health` inside the container, so `/health` is exempt from the HTTPS redirect and host-name filtering. It reveals only the status code.
- **Startup warnings:** the app warns loudly when the public URL is plain HTTP on anything but `localhost`, or when the default database password is used outside `localhost`.

## Alternatives considered

- **A separate migration container or EF migration bundle.** An extra step or service; startup migration with EF's lock is enough for one instance, and the runtime role still keeps requests away from the owner's rights (ADR 0005).
- **Alpine-based images.** musl and globalization quirks; chiseled Ubuntu is just as small, and the `-extra` variant has the time-zone data.
- **The full `aspnet` image.** Has a shell (more attack surface) and is larger. The subcommand approach removes the need for a shell.
- **Requiring `cp .env.example .env`.** Breaks "docker compose up on a clean machine" (§2.3).
- **Publishing the app's port on all interfaces by default.** Convenient for trying Flowe from another machine, but leaves an unencrypted port open next to Caddy, past the host firewall.
- **Passing the commit as a build argument.** Requires every user to set it; with plain `docker compose up` the link would silently point to the wrong version.

## Consequences

- A clean clone plus `docker compose up` gives a working app at `http://localhost:8080`, with the setup code in the log.
- Trying Flowe from another machine without HTTPS needs one variable. Setups with HTTPS need none.
- Backups must cover three volumes: database, files and keys. Losing the keys breaks stored TOTP secrets and OAuth keys and forgets known devices; sessions are stored in the database and survive it (ADR 0010, [docs/self-hosting.md](../self-hosting.md)).
- The build context includes `.git`, which makes the context larger; `.dockerignore` excludes everything else that isn't needed.
- Major PostgreSQL upgrades (beyond 18) need a dump and restore, documented in [docs/self-hosting.md](../self-hosting.md) when they become relevant.
