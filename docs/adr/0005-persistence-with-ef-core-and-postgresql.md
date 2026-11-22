# 0005. Persistence with EF Core and PostgreSQL

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §4.1, §4.2, §5.1, §5.4, §7.1, §10.2, §10.3, §11, §14.3, §14.5 · architecture: [Identifiers](../architecture.md#5-identifiers), [Domain model](../architecture.md#7-domain-model), [Persistence](../architecture.md#8-persistence) · ADR 0027, ADR 0030

## Context

PostgreSQL accessed through EF Core is fixed (§4.1). Clean Architecture places EF Core in Infrastructure (§5.1). The board must load up to 5,000 task summaries in one request (§14.5). Several values must be unique under concurrency (usernames, project keys, column and tag names, ordering keys), with the database as the final arbiter (§7.1). Lists that grow need pagination (§11), and descriptions need text search (§8.7, §12).

Migrations must run without manual steps (§4.2), so the app changes its own schema at startup. If the same database account also served requests, an SQL injection or a bug would run with the right to change the schema, disable the audit log's trigger and change log retention (§10.2, §10.3). The audit log's protection would then be only as strong as the absence of bugs, and §14.3 asks for more.

## Decision

- **One `FloweDbContext`** in Infrastructure, EF Core 10 with Npgsql. snake_case names via EFCore.NamingConventions. `timestamptz` for all timestamps, mapped to UTC `DateTimeOffset`. Entity configurations use the fluent API; Domain stays free of persistence attributes.
- **Write side:** a repository per aggregate, with one load method per need, which also takes the row locks (ADR 0007). **Read side:** read services that project directly into DTOs (`AsNoTracking`). Both interfaces live in Application, which **does not reference EF Core**.
- **Identifiers:**
  - UUID v7 generated in the application from `TimeProvider`; strongly typed ID structs in Domain and Application; plain UUID strings in the API.
  - Task numbers come from a separate `project_task_counters` row, updated with `UPDATE … RETURNING`.
  - Project keys live in a `project_keys` table that keeps retired keys forever.
- **Unique constraints are authoritative.** Use cases pre-check for friendly errors. A translator maps constraint-violation names to the same domain error codes, so races and pre-checks look identical to clients.
- **Raw SQL only with parameters.** Where EF can't express a query efficiently, raw SQL goes through `FromSql` and `ExecuteSql`, which turn interpolated values into parameters. `FromSqlRaw` and `ExecuteSqlRaw` are banned by an analyzer rule. Raw-SQL read services apply the soft-delete rules themselves, and integration tests check them with trashed rows present.
- **Two database roles:**
  - **The owner** (`flowe`) is used only at startup and by the CLI subcommands. It owns the database and has `CREATEROLE`, but isn't a superuser. Compose's superuser (`POSTGRES_USER`) only creates it, on the database container's first initialization, and the app never receives the superuser's password. It applies the migrations, writes the log retention periods, and sets up the runtime role.
  - **The runtime role `flowe_app`** serves requests and runs jobs. It can read and write data, but owns no table, can't run DDL or `TRUNCATE`, can only `SELECT`, `INSERT` and `DELETE` on the audit log, can't update the retention columns, and can't insert or delete rows in `system_settings`, which has exactly one row.
  - At every start the owner creates `flowe_app` if needed, gives it a new random password that exists only in the app's memory, and applies the grants from one idempotent script, so tables from new migrations are covered at once.
- **Migrations** are generated with the repo-local `dotnet-ef` tool and applied at startup by the owner. EF's migration lock makes this safe.
- **Search** uses `pg_trgm` GIN indexes on task title and description with escaped `ILIKE` patterns; queries shaped like `KEY-123` also match task keys.
- **Pagination** is keyset-based with opaque cursors.
- **Board performance:** the description preview and the checklist and attachment counters are stored on the task row and maintained by the aggregate, so the board query reads one table.

## Alternatives considered

- **Exposing `DbContext` (or `IAppDbContext` with `DbSet`s) to Application.** Less code, but the Application layer would depend on EF Core, and query logic would spread into handlers.
- **Dapper for reads.** Faster for some queries, but a second mapping stack. EF projections are fast enough at this scale; raw SQL through EF is available for the few hot paths.
- **Integer or UUID v4 keys.** Integers are enumerable and leak volume; v4 fragments B-tree indexes.
- **PostgreSQL full-text search (`tsvector`).** Stemming isn't needed (English only), and it doesn't do substring matching while typing, which trigram indexes do.
- **Offset pagination.** Unstable under concurrent inserts and slow for deep pages in the audit log.
- **One database role for everything.** Simplest, but then the audit trigger and the retention minimum protect only against honest mistakes, not against an SQL injection.
- **The Compose superuser as the owner.** No init script needed, but the app would hold a superuser password, and a superuser can run programs inside the database container (`COPY … PROGRAM`). A compromised app would then become a compromised database server.
- **A runtime role with a password from the configuration.** Works, but adds a second secret for the operator to choose, store and rotate. A password generated at each start can't be misconfigured or leaked from a file.
- **A separate migration container or EF migration bundle** run with the owner role, so the app itself never holds the owner password. Cleaner separation, but an extra service and a startup order to manage, for protection against a compromised app process, which is out of scope (ADR 0026).

## Consequences

- More interfaces (repositories and read services), in exchange for an Application layer that can be unit-tested without a database and whose boundaries the architecture tests can check.
- Integration tests must cover every read service against real PostgreSQL (ADR 0024).
- Fields kept on the task row (preview, counters) must be maintained by the aggregate; domain tests cover this.
- An SQL injection or a bug can't change the schema or remove the audit log's protection. Code running inside the app process could still read the owner password from the environment.
- The grant script must be kept in step with the schema. An integration test checks that the runtime role can do everything the app needs and is refused what it must not do.
- Operators who point Flowe at their own PostgreSQL server must give the owner account the right to create roles.
