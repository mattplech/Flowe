# 0033. Development database passwords only for local use

- **Status:** Accepted (2026-11-23)
- **Date:** 2026-11-23
- **Revised:** 2026-12-11 (correction: the instructions for operators moved from the README to [docs/self-hosting.md](../self-hosting.md); changing the owner password is described there)
- **Related:** requirements §2.3, §4.2, §14.3 · architecture: [Persistence](../architecture.md#8-persistence), [Security](../architecture.md#22-security), [Deployment and operations](../architecture.md#28-deployment-and-operations) · ADR 0005, ADR 0026

## Context

`docker compose up` must start a working app on a clean machine without any configuration (§2.3). ADR 0026 therefore gives every setting a default in `docker-compose.yml`, including the passwords of the database owner role (`FLOWE_DB_PASSWORD`) and of the PostgreSQL superuser (`FLOWE_DB_SUPERUSER_PASSWORD`). The database port isn't published, and ADR 0026 has the app warn at startup when the owner password is the default while the public URL isn't `localhost`.

Those passwords are published in the repository. While the database can be reached only from the Compose network, they protect little that Docker access doesn't already give away. But a warning in a log is easy to miss, and a published default becomes a real hole the moment the database becomes reachable: a port published for debugging, the development override used on a server, an operator's own PostgreSQL server set up with the same password. The superuser is the more valuable of the two: it can run programs inside the database container.

## Decision

- **The app refuses to start** when the owner password is the development default and the public URL (`FLOWE_PUBLIC_BASE_URL`) isn't a loopback address. The error names the setting to change. Trying Flowe at `http://localhost:8080` still needs no configuration; any installation that others use must set its own password. This replaces the startup warning about the default password in ADR 0026; the warning about plain HTTP stays.
- **The superuser can't sign in over the network.** On first initialization, a script in `deploy/postgres-init/` puts a `reject` rule for the superuser at the top of `pg_hba.conf`. The superuser can sign in only from inside the database container, over the Unix socket (`docker compose exec db psql --username postgres`), so its password protects nothing the network can reach. The database's health check signs in as the owner instead.
- **The public URL is a required setting of the app.** Compose derives its default from the published port, `http://localhost:${FLOWE_HTTP_PORT}`.

## Alternatives considered

- **Only a warning** (ADR 0026). Keeps every setup running, but the operator who needs the warning is the one least likely to read the log.
- **No default passwords**, so `docker compose up` fails until they are set. Safe, but breaks §2.3, which is why ADR 0026 rejected requiring a `.env` file.
- **Random passwords created at first start**, stored in a volume that the database container writes and the app reads. Safe without configuration, but it adds a secret file to manage and back up, and operators who use their own PostgreSQL server would still configure the password themselves.
- **Deciding by the published address** (`FLOWE_HTTP_BIND`) instead of the public URL. The app doesn't see how Compose publishes its port, and behind the Caddy profile the app is reached over the network although the port stays on `127.0.0.1`.
- **A superuser password that only the database container knows**, without a `pg_hba.conf` rule. Still a password that anyone on the Compose network could try; rejecting the superuser over TCP removes the target.

## Consequences

- An installation used by others can't run on the published owner password. Changing it after the database volume exists means changing it in PostgreSQL too; [docs/self-hosting.md](../self-hosting.md) explains how.
- An installation that keeps the default password *and* the default public URL while exposing the app passes the check. That configuration is already broken: links point to `localhost`, and once host filtering is in place (architecture: Security), requests for any other host name are refused, so making the site work at all means setting the public URL, which makes the check apply.
- The superuser rule is added only when a database volume is initialized. Volumes created before it keep accepting the superuser over TCP until the rule is added by hand or the volume is recreated.
- Integration tests run their superuser statements inside the container, exactly as operators do, and a test checks that the superuser is refused over TCP.
