# 0011. Personal access tokens

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §6.4, §6.5, §6.9, §6.10, §6.11, §12, §14.3 · architecture: [Authorization](../architecture.md#6-authorization), [Authentication](../architecture.md#13-authentication), [MCP server](../architecture.md#17-mcp-server) · ADR 0003

## Context

- Tokens are created in the browser, after re-authentication, with a name, a type (REST API or MCP), a scope and a required expiry: default 90 days, at most 1 year (§6.11).
- They are shown once and stored only as a hash, and carry a recognizable prefix per type so secret scanners can detect them.
- A token acts as its owner, limited by its scope, with permissions checked on every request.
- Tokens are revoked by password change, reset and deactivation, and refused while the owner must enrol in 2FA (§6.5).

Most tokens will be used by scripts and AI agents. An agent reads text written by others and may follow instructions hidden in it (§12). A token with its owner's full permissions in every project would let such an agent, or anyone who finds a leaked token, change every project the user can see.

## Decision

- **Format:** `flowe_api_` or `flowe_mcp_`, then 43 base-62 characters from `RandomNumberGenerator` (≈ 256 bits), then a 6-character base-62 CRC32 checksum of the random part. The checksum lets scanners and the server reject malformed tokens without a database lookup.
- **Transport:** accepted only in the `Authorization: Bearer` header — never in query strings, cookies or form fields, where it would end up in logs and browser history.
- **Storage:** SHA-256 of the full token, with a unique index; the token is looked up by hash. Name, type, scope, owner, created at, expires at, last used at (written at most once a minute) and revoked at are stored alongside. The token is never stored or logged.
- **Scope** (§6.11), chosen at creation and fixed afterwards:
  - projects: selected ones (the default) or all, including future ones;
  - access: read-only (the default) or read and write;
  - administration reads: off by default, offered only to users with a read-only administration permission.

  The scope filters the owner's effective access (ADR 0003). OAuth connections use the same scope (ADR 0013).
- **Validation on every request:** checksum → hash lookup → not revoked or expired → owner active → owner's 2FA enrolment satisfied (otherwise `auth.two_factor_enrolment_required`) → the type matches the path (ADR 0004).
- **Actor:** channel `RestApi` or `Mcp`, with the token's name as the client name and the token's scope.
- **Lifecycle:** created and revoked only in the browser (the Sign-in and credentials category), creation with re-authentication, both audited. Users revoke one token or all at once. Expired tokens are deleted by the cleanup job. Revoked tokens stay revoked after reactivation (§6.9).

## Alternatives considered

- **JWT access tokens.** Self-contained, but revocation and the per-request permission check need a lookup anyway, and JWTs are long and leak claims.
- **Slow password hashes (PBKDF2, Argon2) for tokens.** Unnecessary for 256-bit random secrets, which can't be guessed. A plain hash supports indexed lookup and costs microseconds.
- **No scopes; a token has the owner's full permissions on its channel.** Simplest, but a leaked token or a misled agent then reaches every project the user can see.
- **Fine-grained scopes per operation.** See ADR 0003.
- **Editable scopes.** Convenient, but an edit would be one more sensitive operation to secure. Creating a new token is just as quick.

## Consequences

- Secret scanners configured with the token pattern (for example a custom pattern in GitHub secret scanning) can find leaked tokens. Public scanners don't know the pattern unless it is registered with them, which isn't planned.
- Each token request costs one indexed lookup, plus a write at most once a minute.
- The same hashed-credential pattern serves sessions, invite links, reset links and recovery codes.
- Users choose projects and access when creating a token. The defaults are the safe choice, so a user who clicks through gets a read-only token for the projects they picked.
