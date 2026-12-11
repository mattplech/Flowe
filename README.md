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

Use the host name `localhost`, not `127.0.0.1`. Flowe accepts requests only for the host name in its address, `FLOWE_PUBLIC_BASE_URL` (by default `http://localhost:8080`), and answers any other with an empty 400 page. To use another address, set `FLOWE_PUBLIC_BASE_URL` to it; Flowe then answers only at that address.

The first visit opens the setup page, which creates the first account, the Super Admin. It asks for a setup code that only whoever runs the server can read, in the app's log:

```sh
docker compose logs flowe | grep SETUP
```

Each start of the app writes a new code until setup is complete.

## Demo

To look around without setting anything up, start the demo, which comes with sample projects, tasks and accounts:

```sh
docker compose -f docker-compose.demo.yml up --build
```

Then open <http://localhost:8090> and sign in with one of these accounts. They all have the password `flowe-demo-board`:

| Username | Who |
|---|---|
| `john` | Super Admin; Owner of "Website redesign", Admin of "Mobile app", Member of "Product launch", invited to "Office move" |
| `james` | Owner of "Mobile app", Admin of "Website redesign", Viewer of "Product launch" |
| `priya` | Owner of "Product launch", Member of "Website redesign" and "Mobile app" |
| `oliver` | Owner of "Office move", Admin of "Product launch", Member of "Website redesign" and "Mobile app" |
| `lena` | Admin of "Office move", Member of "Product launch", Viewer of "Website redesign", invited to "Mobile app" |

The app also writes them to its log: `docker compose -f docker-compose.demo.yml logs flowe | grep DEMO`.

The demo is a stack of its own and doesn't touch the data of `docker-compose.yml`. Its database lives in memory only: every start begins with fresh sample data, and `docker compose -f docker-compose.demo.yml down` removes everything. Demo mode works only at a local address, because the password above is public.

## Running Flowe for others

Every setting is an environment variable, listed with its default in [.env.example](.env.example). Copy it to `.env` and change what you need.

- **Set the address users open Flowe at**, `FLOWE_PUBLIC_BASE_URL`, e.g. `https://flowe.example.com`. Flowe answers requests for any other host name, such as the server's IP address, with an empty 400 page; only `/health` answers under any name.
- **Set your own database passwords** (`FLOWE_DB_PASSWORD` and `FLOWE_DB_SUPERUSER_PASSWORD`) before the first start. The default owner password is public, so Flowe refuses to start with it unless its address is local. The database applies the passwords only when its volume is created. To change the owner's password later, change it in PostgreSQL too: `docker compose exec db psql --username postgres --command "ALTER ROLE flowe PASSWORD 'new password'"`, then set `FLOWE_DB_PASSWORD` and restart. The superuser can sign in only from inside the database container, as in this command, never over the network.
- **The app's port is published on `127.0.0.1` only.** Docker's port publishing bypasses host firewalls such as `ufw`, so this keeps the unencrypted port private.
- **Serve Flowe over HTTPS.** The included Caddy service obtains a certificate automatically. Point your domain's DNS at the server, then set these four in `.env` and run `docker compose up -d`:

  ```sh
  COMPOSE_FILE=docker-compose.yml:docker-compose.https.yml   # on Windows, separate them with ; instead
  FLOWE_DOMAIN=flowe.example.com
  FLOWE_PUBLIC_BASE_URL=https://flowe.example.com
  FLOWE_TRUSTED_PROXIES=172.31.250.2
  ```

  `COMPOSE_FILE` adds Caddy to every `docker compose` command, upgrades included. `FLOWE_TRUSTED_PROXIES` is Caddy's fixed address: Flowe believes what Caddy reports about the client's address and HTTPS, and nobody else. Flowe then redirects plain HTTP to HTTPS and accepts requests only for its own host name. To switch a running installation over, run `docker compose down` first, because the Compose network changes; the volumes are kept. If `docker compose up` reports that the pool overlaps with another network, another network on the server already uses `172.31.250.0/24`: copy `docker-compose.https.yml`, change the subnet and Caddy's address in the copy and in `FLOWE_TRUSTED_PROXIES`, and name the copy in `COMPOSE_FILE`.
- **Behind a reverse proxy of your own,** set `FLOWE_TRUSTED_PROXIES` to its address, or its network, such as `10.0.0.0/24`. Otherwise Flowe ignores its `X-Forwarded-For` and `X-Forwarded-Proto` headers: every user appears to come from the proxy, and with an HTTPS address the site doesn't load, because Flowe keeps redirecting to HTTPS. The log warns about such a proxy once an hour.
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
