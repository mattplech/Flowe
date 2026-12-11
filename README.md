<div align="center">

<img src="web/src/shared/ui/logo.svg" alt="" width="96" height="96">

# Flowe

**Kanban boards for your team, on your own server.**

[![CI](https://github.com/mattplech/Flowe/actions/workflows/ci.yml/badge.svg)](https://github.com/mattplech/Flowe/actions/workflows/ci.yml)
[![CodeQL](https://github.com/mattplech/Flowe/actions/workflows/codeql.yml/badge.svg)](https://github.com/mattplech/Flowe/actions/workflows/codeql.yml)
[![License: AGPL-3.0-or-later](https://img.shields.io/badge/license-AGPL--3.0--or--later-blue.svg)](LICENSE)

[Quick start](#quick-start) · [Demo](#demo) · [Self-hosting](docs/self-hosting.md) · [Documentation](#documentation) · [Contributing](CONTRIBUTING.md)

<img src="docs/images/board.gif" alt="A Flowe board: a task card is dragged from one column to another" width="900">

</div>

Flowe is a self-hosted kanban app for team task management. A project holds columns, and columns hold tasks. Flowe runs on one server as a single container next to PostgreSQL.

> **Status: in development.** Projects, boards and tasks work, and the rest arrives in the increments of the [delivery plan](docs/architecture.md#31-delivery-plan). There is no release yet.

## Features

**Available now**

- Projects with a key, a Markdown description, a color and tags; favorites and recently opened projects on the home page.
- Boards with colored columns and a pinned done column; tasks with a priority, a due date, assignees, tags and a Markdown description.
- Drag and drop with the mouse, touch or the keyboard, and each user's own sort order for a column.
- Project roles (Owner, Admin, Member, Viewer), invitations and ownership transfer; system roles and invite-only registration.
- Edits by two people at once are caught and shown, with the option to reload or overwrite.
- Light and dark themes, a compact card density, reduced motion, and your own date and time formats.
- Works on phones and tablets as well as on the desktop.

**Planned**

- Live updates: everyone with a project open sees the others' changes and who is online.
- An activity log, a trash and undo.
- Two-factor authentication and an admin area for users and projects.
- Personal access tokens for the REST API, and an MCP server for AI agents acting on behalf of a user.
- My tasks, board filters and WIP limits.

## Built with

.NET 10 and ASP.NET Core, PostgreSQL, EF Core, SignalR, React with TypeScript and TanStack Router and Query, and Docker Compose. The [architecture](docs/architecture.md) explains how it fits together.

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

Before other people use your Flowe, at least:

- set its address, `FLOWE_PUBLIC_BASE_URL`, and your own database passwords;
- serve it over HTTPS, with the included Caddy service or a reverse proxy of your own;
- back up its three volumes: the database, uploaded files and keys.

[docs/self-hosting.md](docs/self-hosting.md) explains each of these, along with upgrades and logs.

## Documentation

| Document | Contents |
|---|---|
| [docs/self-hosting.md](docs/self-hosting.md) | Running Flowe on a server for others |
| [docs/api.md](docs/api.md) | Using the REST API |
| [docs/requirements.md](docs/requirements.md) | What Flowe does and the constraints it is built under |
| [docs/architecture.md](docs/architecture.md) | How Flowe is built |
| [docs/adr/](docs/adr/README.md) | Why it is built that way: one record per decision |
| [CONTRIBUTING.md](CONTRIBUTING.md) | How to build, test and run Flowe, and how to propose changes |
| [CHANGELOG.md](CHANGELOG.md) | What changed in each release |

## Contributing

Contributions are welcome. [CONTRIBUTING.md](CONTRIBUTING.md) explains how to build and test Flowe, which conventions the code follows, and how changes are proposed. To report a security vulnerability, follow [SECURITY.md](SECURITY.md) instead of opening an issue.

## License

Flowe is free software under the [GNU Affero General Public License, version 3 or later](LICENSE) (AGPL-3.0-or-later). You may use, study, change and share it. If you run a modified Flowe that other people use over a network, the license requires you to offer them the source code of your version.
