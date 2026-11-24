# AGENTS.md

Instructions for AI coding agents working on the Flowe repository. Human contributors follow [CONTRIBUTING.md](CONTRIBUTING.md); agents follow it too, plus the rules below.

## Current state

Delivery step 2, the skeleton ([Delivery plan](docs/architecture.md#31-delivery-plan)), is complete apart from the separate tasks below. Step 3, the first demo, comes next.

- **Done: structure and startup.** Six projects with their references, analyzers and banned APIs; central package management; Docker, Compose, CI, CodeQL and Dependabot; database startup with the owner and runtime roles ([ADR 0032](docs/adr/0032-runtime-database-role-named-after-the-database.md)); the development-password check ([ADR 0033](docs/adr/0033-development-database-passwords-only-for-local-use.md)); `/health`.
- **Done: the application core.** Requests and handlers with policies; the pipeline (logging → rate limiting → authorization → validation → transaction); the error catalog; actor and request context; the unit of work with domain events, row locks and the lock-order check; the audit and activity log recorders; the job scheduler with the credential cleanup job.
- **Done: setup and sign-in.** The setup code in the log and the setup page; sign-in and sign-out with server-side sessions, CSRF protection, the per-IP limit, the per-user write limit and the cap on password hashing; the password strength estimate (zxcvbn), with a strength meter on the setup page.
- **Done: the web app.** The app shell with the user menu and the "Source code" link; design tokens and themes; the typed API client; setup and sign-in pages; the Content Security Policy.
- **Done: tests.** Domain, Application, architecture and integration tests; the authorization rule tables and the operation declaration table; Vitest; Playwright for setup, sign-in and accessibility on six browser, device and theme combinations, failing on any Content Security Policy violation.
- **Separate task before step 3:** the drag-and-drop prototype that measures the virtualization threshold (ADR 0023).
- **Separate task after the skeleton:** the transport protections — trusted-proxy forwarded headers, HTTPS redirect, HSTS and host filtering ([Delivery plan](docs/architecture.md#31-delivery-plan)).
- `Flowe.Mcp` contains no code yet; the start page is a placeholder until projects exist.

## Where things are

| Question | Document |
|---|---|
| What must Flowe do? | [docs/requirements.md](docs/requirements.md) — numbered sections, referred to as `§` + number |
| How is it built? | [docs/architecture.md](docs/architecture.md) |
| Why was it built this way? | [docs/adr/](docs/adr/README.md) — one Architecture Decision Record per decision, with an index |
| How do I build, test and run it? | [CONTRIBUTING.md](CONTRIBUTING.md) |

Each document has a table of contents. Read the sections your task touches rather than whole documents.

## Rules

1. **Don't guess.** When a requirement is unclear, missing or contradictory, stop and ask the person you're working with. Never fill the gap with an assumption in code (§2.2).
2. **Build only what is described.** A feature, endpoint, setting, permission or dependency that the requirements don't describe is proposed first. It is built only once it has been agreed and written into the requirements (§2.2).
3. **Record decisions in the same change.**
   - Requirement changes go into `docs/requirements.md`.
   - Design decisions go into an ADR; the format and statuses are in the [ADR index](docs/adr/README.md). Accepted ADRs aren't rewritten; every change to one is dated in its header ([Changing an accepted ADR](docs/adr/README.md#changing-an-accepted-adr)):
     - a correction that leaves the decision as it was is made in place, with a dated **Revised** line;
     - a decision replaced in part gets a new ADR, and the old one stays Accepted with a dated **Revised** line that names the replaced part and links the new ADR;
     - a decision replaced as a whole gets a new ADR, and the old one becomes `Superseded by NNNN (date)`.
   - A Proposed ADR is edited in place, so that it reads as if it were new: no revision notes in the header, no "earlier version" wording. A dropped option becomes an alternative with the reason it lost.
4. **Follow the process:** vertical slices (§2.3), the delivery order (§16.3 and the architecture's [Delivery plan](docs/architecture.md#31-delivery-plan)), and the definition of done (§2.5).
5. **Respect the layers** ([Solution structure](docs/architecture.md#2-solution-structure)):
   - `Flowe.Api` and `Flowe.Mcp` use only `Flowe.Application`;
   - Application never references EF Core, ASP.NET Core or Infrastructure;
   - Domain references nothing.
6. **Every new operation** ([Authorization](docs/architecture.md#6-authorization)):
   - declares its authorization kind on the request, and its policy on the handler: permission, operation category and, where §6.4 lists it, re-authentication;
   - gets a row in the architecture document's operation table and in the authorization tests' declaration table, plus a request factory, so the generated authorization tests cover it ([Testing strategy](docs/architecture.md#25-testing-strategy));
   - once the MCP server exists, also gets an MCP tool, or an entry on the reviewed exemption list.
7. **Follow the conventions** in [Code quality and conventions](docs/architecture.md#27-code-quality-and-conventions). In particular:
   - names come from the glossary (§3), e.g. "task key"; the one exception is the C# type `TaskItem`;
   - the current time comes from `TimeProvider`, never from the system clock;
   - SQL only through EF, or raw SQL with parameters (`FromSql`, `ExecuteSql`), never built from strings;
   - commands take row locks through repository methods, in the lock order of [Concurrency](docs/architecture.md#9-concurrency);
   - every source file starts with `SPDX-License-Identifier: AGPL-3.0-or-later`;
   - no secrets in the repository.
8. **Verify before you finish.** Run what CI runs for the parts you changed ([Building and testing](CONTRIBUTING.md#building-and-testing)): `dotnet format Flowe.slnx --verify-no-changes`, `dotnet build Flowe.slnx` and `dotnet test --solution Flowe.slnx` for the backend; `npm run lint`, `npm run format:check`, `npm run typecheck`, `npm test` and `npm run build` in `web/` for the web app. Regenerate and commit the [generated files](CONTRIBUTING.md#generated-files) your change affects. Never weaken an analyzer, lint rule or test to make a change pass; if a rule seems wrong, ask.

## Writing documentation

- **Write for a general audience:** contributors, reviewers and operators. Describe the project; don't address a particular person or agent.
- **Record what was decided and why,** not who decided it.
- **Notation:** `§` + number refers only to `docs/requirements.md`. Architecture sections are linked by name, ADRs by number.
- **Keep documents in step with the code.** Documentation that matches the change is part of the definition of done (§2.5).
