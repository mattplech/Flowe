# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

The working rules, the current delivery state and the map of the documents are in AGENTS.md, imported here so they aren't repeated:

@AGENTS.md

## Commands

Backend, from the repository root (integration tests need Docker running):

```sh
dotnet build Flowe.slnx                        # also regenerates web/openapi/flowe-v1.json
dotnet test --solution Flowe.slnx              # all test projects
dotnet format Flowe.slnx                       # CI runs it with --verify-no-changes
dotnet test --project tests/Flowe.Architecture.Tests --filter-method "*Domain*"   # one test
dotnet test --project tests/Flowe.Integration.Tests --filter-class "*RuntimeRoleTests"
```

Tests run on xUnit v3 over Microsoft Testing Platform (`global.json` sets the runner), so filters are xUnit's `--filter-method`, `--filter-class`, `--filter-namespace` and `--filter-query`, passed straight to `dotnet test`; there is no VSTest `--filter`.

Web app, from `web/`:

```sh
npm run lint && npm run format:check && npm run typecheck && npm test && npm run build
npx vitest run src/app/router.test.tsx         # one test file
npm run api:generate                           # after the OpenAPI document changes
npm run e2e                                    # needs `docker compose up --detach --build --wait` first
```

Running locally with hot reload: `docker compose -f docker-compose.yml -f docker-compose.dev.yml up --detach db`, then `dotnet run --project src/Flowe.Web` (port 5080) and `npm run dev` in `web/` (port 5173, which proxies `/api`, `/hubs`, `/mcp`, `/oauth`, `/.well-known` and `/health` to the backend).

Migrations: `dotnet tool restore`, then `dotnet ef migrations add <Name> --project src/Flowe.Infrastructure --output-dir Persistence/Migrations`. The app applies them at startup.

After changing a version in `Directory.Packages.props`, run `dotnet restore` and commit the updated `packages.lock.json` files; CI restores in locked mode.

## Architecture in brief

The full picture is in [docs/architecture.md](docs/architecture.md); these are the points that span several files.

- **Six projects, two roles for the host.** `Flowe.Web` is only the composition root: `Program.cs`, DI registration, middleware order, static files, and the CLI subcommands (`healthcheck`, later `emergency-reset`) run by the same executable. All request-handling code lives in `Flowe.Api` (REST, SignalR hubs, authentication handlers, OAuth endpoints) and `Flowe.Mcp`, which see only `Flowe.Application`. They set `DisableTransitiveProjectReferences`, so Domain types are invisible to them and Application's public contracts (requests, DTOs, `…Ref` types) must contain no Domain types. `tests/Flowe.Architecture.Tests` checks what project references can't.
- **Every change follows one path:** adapter (endpoint, tool, hub) → Application pipeline (rate limit → authorize → validate → begin transaction) → handler locks and loads the aggregate → Domain returns a `Result` plus domain events → unit of work writes activity and audit entries in the same transaction and commits → after-commit events go out over SignalR. Expected failures are `Result`s, not exceptions. The decorator order is defined once, in `Flowe.Application/Common/Pipeline/Pipeline.cs`, and registered in `Flowe.Web/Composition/ApplicationServices.cs`; the unit of work and the row-lock interceptor are in `Flowe.Infrastructure/Persistence/` ([Application core](docs/architecture.md#4-application-core), [Concurrency](docs/architecture.md#9-concurrency)).
- **Every new operation** is a request (with exactly one authorization kind) plus a handler with an `OperationPolicy`, and a row in `tests/Flowe.Application.Tests/Common/Authorization/OperationDeclarationsTests.cs`; the architecture tests fail otherwise. Error codes live only in `Errors` (Application).
- **Code is grouped by feature, not by type:** e.g. `Flowe.Application/Tasks/MoveTask/{MoveTask,MoveTaskHandler,MoveTaskValidator}.cs`; REST endpoints under `Flowe.Api/V1/<Feature>/`, one complete folder per API version.
- **Two database roles.** The app connects as the owner role to apply migrations, then creates a runtime role named after the database (ADR 0032) and serves requests through a separate runtime pool with fewer privileges (`src/Flowe.Infrastructure/Persistence/DatabaseInitializer.cs`, `RuntimeRole.cs`). Integration tests assert what the runtime role is refused.
- **Integration tests start the real app.** `TestHost/FloweAppFactory.cs` boots `Program` in Production mode, configured only through settings, against PostgreSQL in Testcontainers; one migrated template database per run, copied per test class.
- **OpenAPI → TypeScript contract.** `dotnet build` writes `web/openapi/flowe-v1.json` (startup skips the database while `OpenApiDocumentGenerator.IsRunning`); `npm run api:generate` turns it into `web/src/shared/api/schema.gen.ts`. TanStack Router generates `web/src/app/routeTree.gen.ts`. All three are committed, never edited by hand, and CI fails if they differ from what the code generates.
- **Frontend folders** (`web/src`): `app/` (start-up, router), `routes/` (file-based, no logic), `features/<feature>/`, `shared/`. Features import from `shared/` and from other features only through their `index.ts`; `eslint-plugin-boundaries` enforces it. Server data lives only in the TanStack Query cache ([Frontend](docs/architecture.md#23-frontend)).

## Pitfalls

- The system clock is a banned API ([BannedSymbols.txt](BannedSymbols.txt)); inject `TimeProvider`. `FromSqlRaw`/`ExecuteSqlRaw` are banned too.
- Warnings are errors and code style is enforced in the build, so a style issue fails `dotnet build`, not just `dotnet format`.
- The app refuses the development database password unless `FLOWE_PUBLIC_BASE_URL` is a loopback address (ADR 0033).
- Requests for any host name but the public URL's get a bare 400, and plain HTTP is redirected while the public URL is HTTPS (ADR 0040). Integration-test clients therefore talk to `https://flowe.test`, the tests' public URL, unless a test passes another `address`.
- `.gitattributes` forces LF line endings, including on Windows.
- **End-to-end tests hit the real rate limits.** Every browser project signs in from the same address and works as the same Super Admin, six at once, so a stack started with the defaults in `docker-compose.yml` soon answers 429. `scripts/check.sh` raises every `FLOWE_RATE_LIMIT_*` setting of `.env.example` for its stack, and CI does the same; set the same when starting one by hand (CONTRIBUTING.md lists them), and add a new limit to all three. Within a spec, register one user (`registerUser` in `web/e2e/users.ts`) and share it between its tests rather than one per test, and keep loops of writes, board loads, key checks and searches under their per-user limits. A sudden 429, or a test that passes alone but fails in the full run, is usually a limit, not a bug.
- **End-to-end tests must wait for the UI to settle, not just appear.** Dialogs, overlays and popovers fade in and out, React Aria holds a new modal at opacity 0 for a few frames on touch devices, and the board snaps its scrolling after a pause. A check that runs mid-animation sees wrong colors (axe reports contrast failures), clicks the wrong element, or misses the final position. Wait with `dialogsSettled` (`web/e2e/dialogs.ts`) or a similar `waitForFunction` on `getAnimations()` and opacity before an axe scan, a screenshot or a position check; rely on Playwright's auto-waiting assertions (`expect(...).toBeVisible()`, `toHaveText`) for the rest. Don't use fixed `waitForTimeout` sleeps to wait for an animation; keep them for a pause the app itself waits for, such as the board's scroll snap in `board.spec.ts`. And treat a test that only fails on some of the six browser and device projects as a timing problem first.
