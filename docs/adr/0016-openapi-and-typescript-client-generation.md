# 0016. OpenAPI and TypeScript client generation

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §2.5, §4.1, §4.3, §5.5, §11 · architecture: [REST API](../architecture.md#15-rest-api), [OpenAPI and the TypeScript client](../architecture.md#16-openapi-and-the-typescript-client)

## Context

The OpenAPI document is generated from the backend, the TypeScript client and types are generated from it, API types are never written by hand, and CI fails when the generated client is out of date (§5.5). The OpenAPI document and interactive docs require authentication (§4.3).

## Decision

- **Document:** the built-in `Microsoft.AspNetCore.OpenApi` (OpenAPI 3.1, with XML doc comments). Document and schema transformers add:
  - `Optional<T>` unwrapping;
  - the error-code enum and Problem Details schemas;
  - security schemes;
  - `maxLength` from Domain limits;
  - the SignalR envelope schemas (ADR 0014), so live messages are typed too.
- **Build-time generation:** `Microsoft.Extensions.ApiDescription.Server` writes one document per API version (`web/openapi/flowe-v1.json`, later `flowe-v2.json`) when `Flowe.Web` builds. The host detects the generator and skips migrations, database access and background jobs. The Docker build turns generation off and uses the committed files.
- **Client:**
  - `openapi-typescript` generates `schema.gen.ts` from the newest version's document; a small script derives `limits.gen.ts` (field limits for inputs).
  - `openapi-fetch` is the runtime client, with middleware for the CSRF header, typed Problem Details, `401` → sign-in, `two_factor_enrolment_required` → enrolment, and `reauthentication_required` → a code or password prompt followed by a retry.
  - TanStack Query hooks are written by hand over the typed client, because cache keys and live-update patching must be under our control.
- **Freshness:** the JSON documents and the generated files are committed. The CI `contract` job rebuilds and regenerates them and fails on any diff. For a frozen API version (ADR 0015), this is what proves that its contract hasn't changed.
- **Interactive docs:** Scalar at `/api/docs` and each version's document at `/api/v1/openapi.json` (and later `/api/v2/…`), all requiring a signed-in user or a REST API token. Scalar's files are served by Flowe, never from a CDN. If Scalar needs more than the strict Content Security Policy allows, its page gets a policy of its own that still loads nothing from other origins; if that isn't enough, the interactive page is dropped and only the documents are published.

## Alternatives considered

- **Swashbuckle.** Not part of the ASP.NET Core templates since .NET 9; the built-in generator covers our needs.
- **NSwag** (document and TypeScript client). Mature, but its TypeScript output is class-heavy and its OpenAPI 3.1 support lags.
- **Orval or @hey-api/openapi-ts with generated TanStack Query hooks.** Less code, but the generated hooks own the cache keys, and the board's cache needs custom keys and patching. These tools also have more breaking-change churn.
- **Kiota.** Heavy runtime and verbose request builders for a single-origin SPA.

## Consequences

- Diffs of the committed OpenAPI file make every API change reviewable.
- Startup code must stay safe to run under the document generator; a test runs the generator in CI.
- The hand-written hooks are thin and typed end to end; any change in the contract breaks compilation at the call sites.
