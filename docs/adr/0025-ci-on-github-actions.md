# 0025. CI on GitHub Actions

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Revised:** 2026-12-07 (triggers and the `e2e` job: CI runs on pull requests and on pushes to `main` only, and the end-to-end tests run in three browser groups against an image built once with a layer cache; [ADR 0043](0043-ci-on-pull-requests-with-end-to-end-tests-split-by-browser.md) records that decision)
- **Related:** requirements §2.3, §2.5, §5.5, §14.1, §14.2, §14.3 · architecture: [Continuous integration](../architecture.md#26-continuous-integration)

## Context

The repository is public on GitHub (§4.1). All tests must run on every push (§14.2). The build must have no warnings, linters and formatters must pass, and the generated client must be current (§2.5, §5.5). `docker compose up` must work on a clean machine (§2.3). Dependencies must stay current and free of known vulnerabilities (§14.3).

## Decision

- **Workflow `ci.yml`** runs on every push and pull request; superseded runs are cancelled.
  - **`backend`:** locked restore, `dotnet format --verify-no-changes`, build with warnings as errors and NuGet audit, then unit, architecture and integration tests (Testcontainers uses the runner's Docker), then a coverage report.
  - **`frontend`:** `npm ci`, ESLint, `prettier --check`, `tsc -b`, Vitest, `vite build`, `npm audit`, which fails on a known vulnerability of any severity, as §14.3 requires ("no packages with known vulnerabilities"). NuGet audit fails the backend build the same way, because warnings are errors.
  - **`contract`:** build the backend, regenerate the OpenAPI document and TypeScript files, `git diff --exit-code`.
  - **`e2e`:** `docker compose up --build` on the clean runner, Playwright (Chromium, Firefox, WebKit, phone viewports); traces uploaded on failure.
- **CodeQL** for C# and JavaScript/TypeScript, on pull requests and weekly.
- **Dependabot:** NuGet, npm, GitHub Actions and Docker base images; weekly; minor and patch updates grouped.
- **Versions:** actions pinned by commit SHA; .NET SDK from `global.json`; Node from `.nvmrc`.
- **No deployment or image publishing for now:** Compose builds from source (§4.2). Publishing to GHCR can be added later without changing the design.
- **Branch protection on `main`,** requiring all jobs, is configured in the repository settings.

## Alternatives considered

- **Other CI providers.** No advantage for a GitHub-hosted public repository; Actions is free for public repositories.
- **Running end-to-end tests against `dotnet run` and `vite dev`.** Faster, but it doesn't prove that the Compose stack works on a clean machine.

## Consequences

- A newly published vulnerability can turn the build red without a code change — intended (§14.3).
- The `e2e` job is the slowest. It runs in parallel with the others and caches Docker layers.
