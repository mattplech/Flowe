# AGENTS.md

Instructions for AI coding agents working on the Flowe repository. Human contributors follow `CONTRIBUTING.md`, which is added with the skeleton.

## Current state

- **There is no code yet.** Build, test and run commands will be added here with the skeleton (delivery step 2).

## Where things are

| Question | Document |
|---|---|
| What must Flowe do? | [docs/requirements.md](docs/requirements.md) — numbered sections, referred to as `§` + number |
| How is it built? | [docs/architecture.md](docs/architecture.md) |
| Why was it built this way? | [docs/adr/](docs/adr/README.md) — one Architecture Decision Record per decision, with an index |

Each document has a table of contents. Read the sections your task touches rather than whole documents.

## Rules

1. **Don't guess.** When a requirement is unclear, missing or contradictory, stop and ask the person you're working with. Never fill the gap with an assumption in code (§2.2).
2. **Build only what is described.** A feature, endpoint, setting, permission or dependency that the requirements don't describe is proposed first. It is built only once it has been agreed and written into the requirements (§2.2).
3. **Record decisions in the same change.**
   - Requirement changes go into `docs/requirements.md`.
   - Design decisions go into an ADR; the format and statuses are in the [ADR index](docs/adr/README.md). Accepted ADRs aren't rewritten: a changed decision gets a new ADR that supersedes the old one.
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

## Writing documentation

- **Write for a general audience:** contributors, reviewers and operators. Describe the project; don't address a particular person or agent.
- **Record what was decided and why,** not who decided it.
- **Notation:** `§` + number refers only to `docs/requirements.md`. Architecture sections are linked by name, ADRs by number.
- **Keep documents in step with the code.** Documentation that matches the change is part of the definition of done (§2.5).
