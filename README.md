# Flowe

Flowe is a self-hosted kanban app for team task management. A project holds columns, columns hold tasks, and everyone with a project open sees each other's changes live. Everything the web app does is also available through a REST API, for automation, and an MCP server, for AI agents acting on behalf of a user. Flowe runs on one server as a single container next to PostgreSQL.

> **Status: in development.** You can set Flowe up and sign in; the features arrive in the increments of the [delivery plan](docs/architecture.md#31-delivery-plan). The app doesn't do anything useful yet.

## Quick start

You need Docker with Compose.

```sh
git clone https://github.com/mattplech/Flowe.git
cd Flowe
docker compose up --build
```

Then open <http://localhost:8080>. No configuration is needed to try Flowe on your own machine.

The first visit opens the setup page, which creates the first account, the Super Admin. It asks for a setup code that only whoever runs the server can read, in the app's log:

```sh
docker compose logs flowe | grep SETUP
```

Each start of the app writes a new code until setup is complete.

## Running Flowe for others

Every setting is an environment variable, listed with its default in [.env.example](.env.example). Copy it to `.env` and change what you need.

- **Set the address users open Flowe at**, `FLOWE_PUBLIC_BASE_URL`, e.g. `https://flowe.example.com`.
- **Set your own database passwords** (`FLOWE_DB_PASSWORD` and `FLOWE_DB_SUPERUSER_PASSWORD`) before the first start. The default owner password is public, so Flowe refuses to start with it unless its address is local. The database applies the passwords only when its volume is created. To change the owner's password later, change it in PostgreSQL too: `docker compose exec db psql --username postgres --command "ALTER ROLE flowe PASSWORD 'new password'"`, then set `FLOWE_DB_PASSWORD` and restart. The superuser can sign in only from inside the database container, as in this command, never over the network.
- **The app's port is published on `127.0.0.1` only.** Docker's port publishing bypasses host firewalls such as `ufw`, so this keeps the unencrypted port private. For HTTPS, set `FLOWE_DOMAIN` and start the included Caddy service, which obtains a certificate automatically: `docker compose --profile https up -d`.
- **Back up three volumes:** the database (`flowe-db`), uploaded files (`flowe-files`) and keys (`flowe-keys`). Without the keys volume, stored authenticator secrets and OAuth keys can't be read, and every browser has to become a known device again. Sessions are kept in the database, so nobody is signed out.
- **Upgrading:** `git pull && docker compose up -d --build`. Database migrations apply automatically.
- **Logs** are JSON, for log collectors. To read them yourself with `docker compose logs flowe`, set `FLOWE_LOG_FORMAT=text` for one readable line per entry.

## Documentation

| Document | Contents |
|---|---|
| [docs/requirements.md](docs/requirements.md) | What Flowe does and the constraints it is built under |
| [docs/architecture.md](docs/architecture.md) | How Flowe is built |
| [docs/adr/](docs/adr/README.md) | Why it is built that way: one record per decision |
| [CONTRIBUTING.md](CONTRIBUTING.md) | How to build, test and run Flowe, and how to propose changes |
| [CHANGELOG.md](CHANGELOG.md) | What changed in each release |

## License

Flowe is free software under the [GNU Affero General Public License, version 3 or later](LICENSE) (AGPL-3.0-or-later). You may use, study, change and share it. If you run a modified Flowe that other people use over a network, the license requires you to offer them the source code of your version.
