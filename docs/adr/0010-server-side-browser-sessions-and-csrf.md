# 0010. Server-side browser sessions and CSRF protection

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §4.2, §5.4, §6.4, §6.9, §11 · architecture: [Authorization](../architecture.md#6-authorization), [Authentication](../architecture.md#13-authentication), [Security](../architecture.md#22-security)

## Context

- Users must see their active browser sessions (device, IP address, sign-in time, last activity) and be able to sign out any session they don't recognise (§6.4).
- Sessions expire 30 days after sign-in, however active they are.
- Changing or resetting the password and deactivation sign the user out immediately.
- Sensitive actions need re-authentication within the last 15 minutes (§6.4).
- Cookies must be HttpOnly, Secure over HTTPS and SameSite, and state-changing requests must be protected against cross-site request forgery (§6.4, §11).
- Session cookies, tokens and OAuth must work side by side (§5.4).

ASP.NET Core's default cookie authentication stores the whole sign-in ticket, encrypted, in the cookie. Such sessions can't be listed, and revoking one needs extra machinery.

A stolen session cookie is the most likely way into an account: malware in the browser, a shared computer, a leaked backup of a browser profile. Without further checks, whoever holds the cookie can do everything the user can, including creating a one-year token that outlives the session, and signing the real user out.

## Decision

- **Sessions are rows in the database.** Signing in creates a `user_sessions` row with:
  - the user;
  - a hash of a 256-bit random token (the cookie holds the token itself);
  - creation time, absolute expiry (creation + 30 days) and last activity;
  - IP address and a readable device description;
  - `reauthenticated_at`;
  - revocation time;
  - a "restricted" flag for users who must still enrol in 2FA;
  - a CSRF token.
- **A custom authentication handler in `Flowe.Api`** reads the cookie and calls an Application use case. The use case finds the session by hash and checks expiry, revocation and the user's status on every request, then returns the actor (channel `Browser`). Last activity is written at most once a minute.
- **The session list** marks the current session. Every other session can be signed out one at a time; the current one only with Sign out. There is no "sign out all other sessions" button: the user picks out what they don't recognise, and a password change signs out everything else anyway.
- **Re-authentication ("sudo mode")**, the approach GitHub and Google use:
  - signing in sets `reauthenticated_at`; so does entering a 2FA code, or the password for users without 2FA, in a dialog the web app shows when the server answers `auth.reauthentication_required`;
  - operations marked in their policy (ADR 0003) require it to be at most 15 minutes old;
  - the operations are listed in §6.4. Signing out another session is one of them, so a thief with only the cookie can't sign the real user out, while the real user, who knows the password and 2FA, can sign the thief out.
  - creating an invite link needs it, because the account it creates would outlive the stolen session;
  - every request under a Super Admin's system access to a project needs it, so a stolen Super Admin session can't read every project. A Super Admin working in such a project for longer than 15 minutes is asked again.
- **The cookie** is `HttpOnly`, `SameSite=Lax`, `Path=/`.
  - When the configured public URL is HTTPS, it is also `Secure` and named `__Host-flowe_session`. Browsers accept that prefix only on secure, host-only cookies.
  - On plain `http://localhost` it is `flowe_session`.
  - `Lax` keeps the OAuth sign-in redirect working when a user arrives from an MCP client.
- **CSRF protection:**
  - Under `/api`, cookie-authenticated requests that change something must send `X-CSRF-Token` equal to the session's CSRF token. The web app reads it from `GET /api/v1/session` and keeps it only in memory.
  - Under `/api`, every state-changing request without a bearer token must come from the app's own origin: a matching `Origin` header or, where a browser omits it, `Sec-Fetch-Site: same-origin`. This also protects sign-in from login CSRF.
  - Live connections (`/hubs`) are checked by `Origin` only, which must be present and match. SignalR's negotiate request is a cookie-authenticated POST, and browsers can't add headers to WebSockets, so the CSRF header can't be required there.
  - `/oauth/token`, `/oauth/register` and `/mcp` are outside these rules: non-browser clients call them without cookies or `Origin`, and none of them accepts the session cookie. `/mcp` has its own `Origin` rule (ADR 0017).
  - Bearer-token requests can't be forged by another site and need no CSRF token.
- **Ending a session also closes its live connections** (ADR 0014).

## Alternatives considered

- **Default cookie authentication** (ticket in the cookie). Stateless, but sessions can't be listed, and revocation needs a round trip through security stamps.
- **Cookie authentication with a server-side ticket store.** Works, but mixes two models: an encrypted cookie *and* a server store. A custom handler of about 100 lines mirrors the token handler and is easier to follow and test.
- **JWTs in browser storage.** Readable by any injected script, and can't be revoked. The wrong trade-off for a browser app.
- **ASP.NET Core's antiforgery tokens.** A valid alternative, designed around HTML forms. A per-session token in a header is simpler for a JSON API.
- **A "sign out all other sessions" button.** Convenient, but in the hands of a thief it signs out the real user everywhere at once. With re-authentication it would be safe, but it adds little next to the password change, which already signs out everything.
- **Signing out other sessions without re-authentication.** Simpler, but the thief and the real user could then sign each other out in turns.
- **No re-authentication; rely on short sessions.** Short sessions annoy every user every day and still leave a window in which a stolen cookie can do everything.

## Consequences

- One indexed database lookup per browser request, which is negligible at the target scale.
- Sessions, revocation and login history are ordinary queries and are easy to test with a fake clock.
- The web app must add the CSRF header, and answer `auth.reauthentication_required` with a dialog; the API client's middleware does both in one place.
- Users who signed in more than 15 minutes ago enter a code before sensitive actions. These actions are rare, so this costs little.
