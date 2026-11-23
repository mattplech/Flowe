# 0032. Runtime database role named after the database

- **Status:** Accepted (2026-11-23)
- **Date:** 2026-11-22
- **Related:** requirements §4.2, §14.2, §14.3 · architecture: [Persistence](../architecture.md#8-persistence), [Testing strategy](../architecture.md#25-testing-strategy) · ADR 0005, ADR 0024

## Context

ADR 0005 gives the app two database roles: the owner, used at startup, and a runtime role that serves requests. At every start, the owner creates the runtime role if it doesn't exist and gives it a new random password, which exists only in the app's memory. ADR 0005 names that role `flowe_app`.

PostgreSQL roles belong to the whole server, not to one database. With one fixed name, two apps that use the same server share one runtime role, and each start of either app replaces the password the other one is using. Connections that are already open keep working, but the other app can no longer open new ones.

This happens in two places:

- **Integration tests** (ADR 0024) run one PostgreSQL server per test run, with a copy of a migrated template database for each test class, so that classes can run in parallel. Each class starts its own app. With a shared role, every start breaks the connection pools of the classes already running.
- **Installations that share a PostgreSQL server.** ADR 0005 expects operators to point Flowe at their own server. Two installations on one server, each with its own database, would break each other at every restart.

## Decision

- **The runtime role is named after the database: `<database>_app`.** With the default database name `flowe`, it is `flowe_app`, as before.
- **The database name is restricted** to lower-case letters, digits and underscores, starting with a letter, at most 59 characters (`FLOWE_DB_NAME`). The role name then stays a plain PostgreSQL identifier within the 63-character limit, and the app refuses to start with any other name.
- **Everything else about the role stays as ADR 0005 describes it:** created by the owner if it doesn't exist, a new random password at every start, the same grants.

## Alternatives considered

- **Keep `flowe_app` and run integration test classes one at a time.** No design change, but the generated authorization tests will be the largest test suite, and running its classes one at a time would make every CI run noticeably slower. Installations that share a server would still break each other.
- **Keep `flowe_app` and give every app instance of a test run the same password**, through a replaceable password generator. Production behaviour would be unchanged, but tests would no longer start the app exactly the way production does, and installations that share a server would still break each other.
- **A separate PostgreSQL server per test class.** Removes the conflict, but each container takes seconds to start, which is the cost the template databases of ADR 0024 avoid.
- **A configurable runtime role name.** Solves both cases, but adds a setting that operators must keep distinct by hand. Deriving the name from the database name gives the same result without one.

## Consequences

- Test classes and installations that share a PostgreSQL server never touch each other's runtime role.
- An integration test checks that the app serves requests as the role named after its database.
- Database names are more restricted than PostgreSQL allows. Names with upper-case letters or other characters can't be used.
- Renaming the database leaves the old runtime role behind on the server. It has no password the app knows and can be dropped by hand.
