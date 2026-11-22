# 0015. REST API conventions and versioning

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §5.2, §5.5, §11, §12, §14.4 · architecture: [Solution structure](../architecture.md#2-solution-structure), [Identifiers](../architecture.md#5-identifiers), [REST API](../architecture.md#15-rest-api), [Documentation](../architecture.md#30-documentation) · ADR 0016

## Context

The REST API exposes everything the app can do (§11). It must offer:

- resource-oriented JSON with partial updates and filtering;
- pagination for lists that grow;
- optional conflict detection;
- error responses with stable codes;
- 404 for projects the caller can't see;
- times in the user's time zone (§14.4).

The architecture must define how the API is versioned (§11). The web app is a client of the same API. Scripts and agents depend on the API, so breaking changes must be announced clearly and in a predictable place, and an old version must keep behaving exactly as before for at least 6 months.

Most breaking changes don't add or remove endpoints; they change the shape of an existing one: a renamed field, a changed type, a different default. Whatever the versioning scheme, the old version needs its own types for every endpoint whose shape changes, and something must prove that it hasn't changed.

## Decision

- **Versioning:**
  - All endpoints live under `/api/v1`. Within a version, only additive changes are allowed: new endpoints, new optional fields, new enum values. Clients are told to tolerate unknown fields and values.
  - **Each version is a complete folder** in `Flowe.Api` (`V1/`, `V2/`, …) with all its endpoints, and its own request and response types wherever they differ from Application's.
  - **A breaking change** creates the next version by copying the whole current folder and making the change in the copy only. The old version is frozen: its code changes only to keep compiling against Application and to fix bugs. When Application's contracts change, the frozen version gets its own copies of the old types, with mapping, so its JSON stays the same.
  - **Each version has its own committed OpenAPI document.** CI fails when a frozen version's document changes (ADR 0016).
  - Both versions call the same Application layer; only adapter code is duplicated (§5.2).
  - The hub and the web app's sign-in endpoints aren't versioned, because only the web app uses them, and it is deployed together with the server.
- **Deprecation has one home:** the API guide `docs/api.md` holds the policy and a table of current deprecations. Every other place points there:
  - `CHANGELOG.md` lists the deprecation under "Deprecated" in the release that introduces it;
  - the old version's OpenAPI document marks its operations deprecated;
  - the old version's responses send `Deprecation` and `Sunset` headers (RFC 9745 and RFC 8594).
- **Grace period:** a deprecated version stays available for at least 6 months after the announcement, then its folder is deleted. The web app moves to the new version first.
- **Style:** minimal APIs grouped per feature; kebab-case paths; camelCase JSON; enums as strings.
- **Identifiers:** projects and tasks can be addressed by key or internal ID; a value that parses as a UUID is an ID. Everything else uses IDs. Responses always contain both forms.
- **Partial updates:** `PATCH` fields that are left out stay unchanged; `null` clears a field (where clearing is allowed). An `Optional<T>` type with a JSON converter and an OpenAPI transformer makes this explicit in the contract.
- **Conflicts:** edits may include `version` (ADR 0007). A conflict answers 409 `concurrency.conflict` with the current state.
- **Errors:** Problem Details with:
  - `type` = `urn:flowe:error:<code>` and the code itself in `code`;
  - every invalid field listed in `errors`;
  - `traceId`.

  No stack traces or internal messages. 429 and 503 responses include `Retry-After`.
- **Visibility:** anything inside a project the caller can't see answers 404.
- **Lists:** naturally small lists return everything. Growing lists return `{ items, nextCursor }` (default 50, at most 200 per page). The board is unpaginated by design (§14.5).
- **Transport:**
  - responses carry `Cache-Control: no-store`, except avatars, whose content-addressed URLs are cached for a year as `private, immutable`;
  - no CORS headers, so other sites' scripts can't read responses;
  - responses are compressed, except those containing secrets (session, new tokens, recovery codes, 2FA enrolment), which protects against the BREACH attack;
  - JSON bodies are limited to 1 MB, uploads to their configured limits.
- **Time:** `Flowe.Api` converts timestamps to and from the user's zone (ADR 0021).

## Alternatives considered

- **Versions in headers or media types.** Less visible, and awkward from scripts and curl.
- **No versioning.** A clear path for breaking changes is cheap insurance for a public automation API.
- **Per-endpoint version ranges** (each endpoint marked with the version that introduced it and the one that removed it, all in one place). Neat for endpoints that are added or removed, but it doesn't help with changed shapes, which are the common case; each changed endpoint would still need separate types per version, mixed into the shared code. Separate folders keep each version readable on its own and make deleting an old version trivial.
- **Deprecations announced only in release notes.** Easy to miss; users of an API look in the API documentation and in responses.
- **JSON Patch (RFC 6902).** Verbose and awkward in generated clients; overkill for flat fields.
- **ETag / If-Match for conflicts.** Allowed, but a body field works the same way for REST, MCP and the generated client.
- **Keys only, or IDs only, in paths.** Keys only would break clients that stored IDs; IDs only would make URLs unreadable and differ from MCP (§12).
- **MVC controllers.** Heavier than needed for thin adapters.

## Consequences

- The web app uses the public API all the time, so the API can't drift from what scripts use.
- The `Optional<T>` converter and schema transformer need contract tests.
- Error codes are part of the public contract and are published in OpenAPI.
- While two versions live, a bug fix in adapter code may have to be made in both. Adapters are thin, so the copies are small.
- Every breaking change costs a parallel version for at least 6 months, which encourages additive design.
