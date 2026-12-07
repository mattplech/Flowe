# 0024. Testing strategy

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Revised:** 2026-12-07 (context: §14.2 now asks for the tests on every pull request and every push to `main`, rather than on every push, as [ADR 0043](0043-ci-on-pull-requests-with-end-to-end-tests-split-by-browser.md) records; the decision is unchanged)
- **Related:** requirements §2.5, §5.1, §6.4, §6.5, §6.10, §6.11, §8.6, §9.1, §14.2 · architecture: [Testing strategy](../architecture.md#25-testing-strategy) · ADR 0003, ADR 0007

## Context

§14.2 requires:
- unit tests for domain rules, use cases and frontend logic;
- integration tests against real PostgreSQL, never an in-memory substitute;
- authorization tests for every operation across every project role, system role, access channel and credential scope, and for re-authentication, including the 2FA cases;
- end-to-end tests for key flows;
- architecture tests;
- all of it in CI on every pull request and every push to `main`.

§8.6 adds an automated contrast test for the tag palette.

The authorization requirement is the hard one. About 150 operations × about 12 kinds of actor × 4 channels × several scopes is tens of thousands of cases. Written out by hand, the table would be a second implementation of the permission rules, as long as the code it tests and with its own mistakes. Derived from the production code, it would only prove that the code agrees with itself.

## Decision

- **.NET tools:** xUnit v3 on Microsoft Testing Platform, Shouldly for assertions, NSubstitute for doubles, `FakeTimeProvider` for time.
- **Domain and Application unit tests:** domain invariants and value objects; handlers with doubles of ports; each pipeline decorator in isolation.
- **Integration tests:** `WebApplicationFactory` with Testcontainers PostgreSQL. One container per run; migrations are applied once to a **template database**, and each test class gets its own clone (`CREATE DATABASE … TEMPLATE …`). That is fast and allows parallel classes. Tests go through real HTTP, hubs and the MCP SDK client, with the app connected as the runtime database role (ADR 0005).
- **Authorization, in three layers:**
  1. **Rules as small tables,** copied by hand from the requirements: category × channel, project permission × project role, system permission × system role, and the rules for 2FA enrolment, scopes, re-authentication, rank and system access. The production decision function is tested exhaustively against them (about 100 rows).
  2. **One declaration row per operation,** written by hand: kind, category, permission, query or command, re-authentication. A test compares it with the handlers' policies; reviewers compare it with the architecture document's operation table. An operation without a row fails the build.
  3. **Generated wiring tests:** for every operation × actor × channel × scope, the expected outcome is computed from layers 1 and 2, and the request is sent through REST, MCP or both. One hand-written factory per operation builds a valid request; allowed changes run on objects created for the case. Read-only cases share seeded fixtures.

  Hand-written integration tests cover what doesn't fit a table: rank rules among members, the Owner rules, trash visibility, assignability, the mandatory 2FA cases of §14.2, and a cross-project reference for every request that takes references, which must answer "not found". MCP cases also check that forbidden operations have no tool.
- **Concurrency tests:** two requests at once against real PostgreSQL, with a test hook that pauses the first transaction after it has taken its locks. They cover each kind of command in ADR 0007, and fail on a lock-order violation.
- **Database-role tests:** the runtime role is refused `UPDATE` and young-row `DELETE` on the audit log, `TRUNCATE`, DDL, changes to the retention columns, and inserting or deleting `system_settings` rows.
- **Architecture tests** (ArchUnitNET): project references, forbidden packages per layer, one authorization kind per request, a policy on every handler, one handler per request, presentation without Infrastructure, sealed handlers.
- **Shared vectors:** `tests/shared/*.json` (ordering keys; project-key generation) are run by both the .NET and TypeScript suites.
- **Frontend:**
  - Vitest with Testing Library, user-event and MSW, for components and pure logic: sorting, placement, filters, cache patching, dates.
  - A WCAG contrast test over the tag and priority palettes in both themes, including the trash tints.
  - A render-scoping test: patching one task re-renders only that card.
- **End to end:** Playwright against the Compose stack built from source:
  - setup, with the code read from the container log;
  - sign-in with 2FA (codes from `otpauth`);
  - creating a project;
  - creating and dragging a task with mouse and keyboard;
  - a live update between two browser contexts.

  It runs on Chromium, Firefox and WebKit with phone viewports and both themes, with `@axe-core/playwright` accessibility checks.

## Alternatives considered

- **EF Core in-memory provider or SQLite.** Forbidden for integration tests, and they hide PostgreSQL behaviour such as collation, constraints, locks and `ILIKE`.
- **Respawn to reset one database between tests.** Works, but serializes tests; cloning templates is faster and isolates classes.
- **FluentAssertions.** Commercially licensed since version 8.
- **Moq.** Past trust issue (SponsorLink); NSubstitute is equally capable.
- **A complete hand-written matrix.** Independent of the code, but thousands of rows that nobody can review, and that drift from the requirements unnoticed.
- **Deriving expectations from the production policies.** That would only test that the code agrees with itself. Layer 2 is written separately and compared with the code, so a wrong policy shows up as a difference.
- **Testing only a sample of actors per operation.** Fast, but a wrong permission on one role would go unnoticed. With generated cases, covering everything costs no extra writing.

## Consequences

- The rules that matter are written down once, small enough to review against the requirements line by line.
- The generated tests are many. Read-only cases share fixtures, mutating cases create their own objects, and the runtime is watched in CI.
- Docker is required to run integration tests locally (Docker Desktop on Windows).
- A new operation can't be merged without its declaration row, a request factory, its category and, if allowed on MCP, a tool.
