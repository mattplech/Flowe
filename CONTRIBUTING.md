# Contributing to Flowe

Flowe is meant to show what a clean, well-tested codebase looks like (requirements §1.1). Contributions are welcome. This guide explains how to build, test and run the app, which conventions the code follows, and how changes are proposed and reviewed.

## Contents

1. [Before you start](#before-you-start)
2. [Prerequisites](#prerequisites)
3. [Building and testing](#building-and-testing)
4. [Running the app](#running-the-app)
5. [Generated files](#generated-files)
6. [Conventions](#conventions)
7. [Proposing changes](#proposing-changes)
8. [Troubleshooting](#troubleshooting)
9. [License](#license)

## Before you start

| Question | Document |
|---|---|
| What must Flowe do? | [docs/requirements.md](docs/requirements.md) |
| How is it built? | [docs/architecture.md](docs/architecture.md) |
| Why was it built this way? | [docs/adr/](docs/adr/README.md) |

Each document has a table of contents; read the sections your change touches. The architecture's [Solution structure](docs/architecture.md#2-solution-structure) explains where code goes.

## Prerequisites

- **.NET SDK 10**, at least the version in [global.json](global.json); newer 10.0 feature bands are used automatically.
- **Node.js** of the version in [.nvmrc](.nvmrc), with the npm that comes with it.
- **Docker** with Compose: the integration tests start PostgreSQL in a container, and the end-to-end tests run against the Compose stack. On Windows and macOS, Docker Desktop must be running.

## Building and testing

### Backend

Run from the repository root:

```sh
dotnet build Flowe.slnx               # also writes web/openapi/flowe-v1.json
dotnet test --solution Flowe.slnx     # unit, architecture and integration tests; needs Docker
dotnet format Flowe.slnx              # fixes formatting; CI checks it with --verify-no-changes
```

- Warnings are errors, and the build enforces code style and refuses banned APIs such as the system clock ([BannedSymbols.txt](BannedSymbols.txt)).
- Packages are restored from lock files. After changing a package version in [Directory.Packages.props](Directory.Packages.props), run `dotnet restore` and commit the updated `packages.lock.json` files.
- Coverage: add `--coverlet --coverlet-output-format cobertura --results-directory TestResults` to `dotnet test`.

### Web app

Run from `web/`:

```sh
npm ci
npm run lint            # ESLint, including the folder boundaries of the architecture's Frontend section
npm run format          # Prettier; `npm run format:check` only checks
npm run typecheck
npm test                # Vitest
npm run build
```

### End-to-end tests

The Playwright tests run against the app as Compose builds it from source. Every browser signs in from the same address and works as the same Super Admin, six browsers at once, so every rate limit of `.env.example` is raised for them.

Linux:

```sh
export FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE=1000
export FLOWE_RATE_LIMIT_WRITES_BURST=1000
export FLOWE_RATE_LIMIT_WRITES_PER_SECOND=1000
export FLOWE_RATE_LIMIT_BOARD_LOADS_PER_MINUTE=1000
export FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_MINUTE=1000
export FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_DAY=10000
export FLOWE_RATE_LIMIT_CREDENTIAL_CREATIONS_PER_HOUR=1000
export FLOWE_RATE_LIMIT_UPLOADS_PER_MINUTE=1000
export FLOWE_RATE_LIMIT_SEARCHES_PER_MINUTE=1000
export FLOWE_RATE_LIMIT_LOG_QUERIES_PER_MINUTE=1000
export FLOWE_LOG_FORMAT=json
docker compose up --detach --build --wait
cd web
npx playwright install    # once, to download the browsers
npm run e2e
cd ..
docker compose down --volumes
```

Windows:

```bat
set "FLOWE_RATE_LIMIT_ANONYMOUS_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_WRITES_BURST=1000"
set "FLOWE_RATE_LIMIT_WRITES_PER_SECOND=1000"
set "FLOWE_RATE_LIMIT_BOARD_LOADS_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_PROJECT_KEY_CHECKS_PER_DAY=10000"
set "FLOWE_RATE_LIMIT_CREDENTIAL_CREATIONS_PER_HOUR=1000"
set "FLOWE_RATE_LIMIT_UPLOADS_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_SEARCHES_PER_MINUTE=1000"
set "FLOWE_RATE_LIMIT_LOG_QUERIES_PER_MINUTE=1000"
set "FLOWE_LOG_FORMAT=json"
docker compose up --detach --build --wait
cd web
npx playwright install
npm run e2e
cd ..
docker compose down --volumes
```

Settings can also go in the `.env` file in the repository root, which Compose reads.

- The tests open the app at its public URL, as Compose resolves it: `FLOWE_PUBLIC_BASE_URL`, otherwise `http://localhost:` followed by `FLOWE_HTTP_PORT` or 8080, each taken from the environment, otherwise from `.env` ([web/playwright.config.ts](web/playwright.config.ts)). Any other address fails: the app answers only at the public URL's host name, and refuses changes, setup included, from any other origin.
- The first test completes setup through the setup page, with the setup code it reads from `docker compose logs flowe`. Against a stack that is already set up, it is skipped, and the other tests sign in with the account it created ([web/e2e/superAdmin.ts](web/e2e/superAdmin.ts)). A stack set up in any other way, such as by hand in a browser, doesn't have that account: the setup test then fails, saying so, and the other tests don't run. `docker compose down --volumes` deletes the database, so the next run starts from setup again.
- To keep a stack of your own untouched, run the tests against a separate one: set `COMPOSE_PROJECT_NAME` (for example `flowe-e2e`) and `FLOWE_HTTP_PORT` in the environment, and `FLOWE_PUBLIC_BASE_URL` with the same port if `.env` sets it, for both the `docker compose` commands and `npm run e2e`.
- The tests fail on any accessibility violation axe finds, and on any Content Security Policy violation the browser reports.

### Checking a change before committing

One script runs the steps above and regenerates the [generated files](#generated-files): `scripts/check.sh` on Linux and macOS, `scripts\check.cmd` on Windows. Run it from any folder:

```sh
scripts/check.sh              # everything, end-to-end tests included
scripts/check.sh --no-e2e     # without the end-to-end tests and their stack
```

- It stops at the first step that fails and names it. Formatting is only checked; `dotnet format Flowe.slnx` and `npm run format` fix it.
- It runs `dotnet restore` without `--locked-mode`, so lock files changed by [Directory.Packages.props](Directory.Packages.props) are regenerated rather than refused. At the end it lists the generated files that differ from the index, to be reviewed and committed with the change.
- The end-to-end tests run against a stack of their own: the Compose project `flowe-check` on <http://localhost:8091>, or `FLOWE_CHECK_PROJECT` and `FLOWE_CHECK_PORT` if they are set. It is configured from [.env.example](.env.example) instead of `.env`, with the settings of the previous section, which are set for the script only. The script deletes that stack and its volumes before and after the tests, so each run starts from setup; any other stack is left untouched.

## Running the app

**The whole stack**, as users run it: `docker compose up --build`, then open <http://localhost:8080>. No `.env` file is needed; [.env.example](.env.example) lists every setting and its default. The first visit opens the setup page, which asks for the setup code from the log: `docker compose logs flowe | grep SETUP`.

**While developing**, with hot reload:

1. Start only the database, published on `127.0.0.1:5432`:

   ```sh
   docker compose -f docker-compose.yml -f docker-compose.dev.yml up --detach db
   ```

   Database tools connect as the owner, `flowe`. The superuser can sign in only from inside the container (`docker compose exec db psql --username postgres`), never over the network (ADR 0033).

2. Start the backend at <http://localhost:5080>. It runs in the Development environment and reads [appsettings.Development.json](src/Flowe.Web/appsettings.Development.json), which points it at that database:

   ```sh
   dotnet run --project src/Flowe.Web
   ```

   Until setup is complete, its console shows the setup code at every start. The console shows the log as text; the image logs JSON unless `FLOWE_LOG_FORMAT=text` is set.

3. Start the web app at <http://localhost:5173>. Vite forwards `/api`, `/hubs`, `/mcp`, `/oauth`, `/.well-known` and `/health` to the backend, so the browser sees one origin, as in production:

   ```sh
   cd web
   npm run dev
   ```

**With sample data:** `docker compose -f docker-compose.demo.yml up --build` runs the demo at <http://localhost:8090>, with the accounts listed in the [README](README.md#demo) (requirements §4.6). To develop against it with hot reload, start only its database, published on `127.0.0.1:5433` and kept in memory, and run the backend with the `Demo` launch profile, which sets `FLOWE_DEMO=true` and that port; then start the web app as in step 3:

```sh
docker compose -f docker-compose.demo.yml up --detach db
dotnet run --project src/Flowe.Web --launch-profile Demo
```

The first start adds the sample data. Later starts against the same database add nothing; `docker compose -f docker-compose.demo.yml down` empties it. When a feature changes what the app can show, its slice extends the sample data in `src/Flowe.Application/Demo/DemoContent.cs` (requirements §2.5).

**Open the app at `localhost`, not `127.0.0.1`.** The app accepts requests only for the host name in `FLOWE_PUBLIC_BASE_URL` and answers any other with a bare 400 (ADR 0040). The port isn't compared. That host name is `localhost` for both ways of running it: `http://localhost:8080` for the stack (with `FLOWE_HTTP_PORT` in place of 8080 if it is set) and `http://localhost:5173` in [appsettings.Development.json](src/Flowe.Web/appsettings.Development.json). Vite keeps the browser's `Host` header when it forwards requests, so the backend sees the name typed in the browser. To work at another address, set `FLOWE_PUBLIC_BASE_URL` to it; `localhost` then gets the 400 instead, because only one host name is accepted. `FLOWE_HTTP_BIND=127.0.0.1` in `.env.example` is the address Docker publishes the port on, not the address to open.

**Migrations** are generated with the repository's own `dotnet-ef` and applied by the app at startup:

```sh
dotnet tool restore
dotnet ef migrations add <Name> --project src/Flowe.Infrastructure --output-dir Persistence/Migrations
```

## Generated files

These files are generated, committed, and compared in CI, which fails when they differ from what the code generates (ADR 0016):

| File | Regenerated by |
|---|---|
| `web/openapi/flowe-v1.json` | `dotnet build`: the OpenAPI document of REST API version 1 |
| `web/src/shared/api/schema.gen.ts` | `npm run api:generate` in `web/`, after the OpenAPI document changes |
| `web/src/shared/api/limits.gen.ts` | `npm run api:generate` in `web/`: the text limits of the request fields, for forms |
| `web/src/app/routeTree.gen.ts` | `npm run dev` or `npm run build` in `web/`, after routes change |
| `web/src/shared/tokens/tokens.gen.css` | `npm run dev` or `npm run build` in `web/`, after the design tokens in `tokens.ts` change |

Never edit them by hand.

## Conventions

The conventions are described once, in the architecture's [Code quality and conventions](docs/architecture.md#27-code-quality-and-conventions) section. The ones contributors meet first:

- Every source file starts with `SPDX-License-Identifier: AGPL-3.0-or-later`.
- Names come from the glossary (requirements §3).
- Code is grouped by feature, not by technical type; namespaces follow folders.
- The current time comes from `TimeProvider`, never from the system clock.
- SQL goes through EF Core, or through `FromSql` and `ExecuteSql` with parameters; it is never built from strings.
- Comments explain why, not what.
- Test names are sentences that state the expected behaviour, e.g. `The_runtime_role_cannot_create_tables`.

## Proposing changes

- **Requirements come first.** A feature, endpoint, setting, permission or dependency that the requirements don't describe is proposed in an issue and written into [docs/requirements.md](docs/requirements.md) before it is built (§2.2).
- **Design decisions are recorded** in an ADR, in the same change. Accepted ADRs aren't rewritten. A changed decision gets a new ADR: when it replaces only part of the old one, the old one stays Accepted and gets a dated **Revised** line linking the new ADR; when it replaces all of it, the old one becomes *Superseded*, with the date. A correction that leaves the decision as it was is made in place and dated in a **Revised** line. [Changing an accepted ADR](docs/adr/README.md#changing-an-accepted-adr) has the details.
- **Changes are vertical slices** (§2.3): one feature through every layer, with its migration, tests and documentation.
- **A change is done** when it meets the definition of done (§2.5): it works in the UI and through the REST API, authorization is tested, every CI job passes, and the documentation matches the code.
- **Workflow:** work on a branch and open a pull request against `main`. Every CI job must pass before a pull request is merged, and a review checks the change against the requirements and the architecture.

## Troubleshooting

**`docker compose up` reports that port 8080 is not available.** Another program uses the port, or, on Windows, the port is in a range the system reserves (`netsh interface ipv4 show excludedportrange protocol=tcp` lists them). Publish the app on another port, e.g. `FLOWE_HTTP_PORT=8480`, in `.env` or the environment. The end-to-end tests read the same variable, from either place.

**Pages load, but signing in, setup and every other change fail with 403 and "Requests that change something must come from Flowe's own pages, or carry a token."** The address in the browser differs from `FLOWE_PUBLIC_BASE_URL` in its port or scheme. The host filter compares only the host name, so pages load, but the CSRF check compares the whole origin, port included (ADR 0010). `FLOWE_PUBLIC_BASE_URL` must be exactly the address opened in the browser: after changing `FLOWE_HTTP_PORT`, change the port in `FLOWE_PUBLIC_BASE_URL` too, and while developing, use Vite's address (port 5173), not the backend's. To reach the app from another machine, set `FLOWE_PUBLIC_BASE_URL` to the machine's address, such as `http://10.0.0.6:8080`, and `FLOWE_HTTP_BIND=0.0.0.0`, or start Vite with `npm run dev -- --host`. Then open that address on every machine, this one included, because `localhost` gets a 400. A public URL that isn't a local address also needs a `FLOWE_DB_PASSWORD` of its own (see below).

**Integration tests fail to start a container.** Docker isn't running, or the current user can't reach it.

**The app stops with "FLOWE_DB_PASSWORD is still the development password".** The public URL isn't a local address, so the published default password isn't accepted (ADR 0033). Set `FLOWE_DB_PASSWORD`; for an existing database, change the owner's password in PostgreSQL too, as [Database passwords](docs/self-hosting.md#database-passwords) describes.

**The end-to-end setup test fails with "The stack is already set up, but signing in as e2eadmin fails".** The stack was set up with an account other than the one the setup test creates, for example by hand in a browser. The setup test doesn't set up a stack twice, so that account is never created. Run the tests against a new stack: `docker compose down --volumes` deletes the database and all of its data, or a separate `COMPOSE_PROJECT_NAME` leaves the existing stack untouched ([End-to-end tests](#end-to-end-tests)).

**End-to-end tests that create projects time out after several runs against the same stack.** Each run creates about 30 projects for the test account, and a user may own at most 100 (`FLOWE_MAX_OWNED_PROJECTS_PER_USER`), so the fourth run is refused. Run the tests against a new stack, as above.

**A database created before a change to `deploy/postgres-init/` doesn't have it.** The init scripts run only when the database volume is created. A development database without data worth keeping can be recreated with `docker compose down --volumes`, which deletes all of its data.

## License

Flowe is licensed under the [GNU Affero General Public License, version 3 or later](LICENSE). Contributors keep the copyright of their contributions and license them under the same terms; there is no contributor agreement (ADR 0028).
