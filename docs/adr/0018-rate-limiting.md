# 0018. Rate limiting

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Related:** requirements §6.4, §6.5, §6.11, §7.1, §12, §14.3 · architecture: [Rate limiting](../architecture.md#20-rate-limiting), [Security](../architecture.md#22-security) · ADR 0012

## Context

§14.3 requires:

- per-IP limits on anonymous sign-in-related endpoints;
- per-token limits;
- per-user limits, counted across all channels, on expensive operations and bursts of writes;
- sign-in throttling per IP address and per username that gets stricter with repeated failures, without a hard lockout (§6.4);
- a per-user limit on project-key availability checks (§7.1);
- caps on how much expensive work runs at the same time;
- every limit changeable in the server configuration.

Exceeded limits answer HTTP 429 with `Retry-After`, but **MCP errors** at `/mcp`. Normal work, such as fast dragging or changing 20 tasks in a row, must never hit a limit. There is exactly one app instance.

Several weaknesses need attention:

- **Slowing down a victim:** usernames aren't secret, so throttling per username lets anyone slow down any user's sign-in, including every Super Admin.
- **Shared IP addresses:** everyone in an office may share one public address, so the per-IP throttle can make colleagues slow each other down.
- **2FA guessing:** an attacker who knows a password has only the code left to guess. The number of attempts per day decides how long the account holds, and a restart must not reset the count.
- **Bursts of expensive work:** rate limits count requests over time. Fifty sign-ins in the same second each hash a password for 50–150 ms of CPU, and a handful of large images each need up to 250 MB of memory.

## Decision

Rate limiting has two layers, kept in memory except where noted.

1. **HTTP middleware** (ASP.NET Core rate limiting) for anonymous endpoints, counted per client IP address after forwarded headers are processed: sign-in steps, setup, registration and the invite check, completing a reset, OAuth registration and token endpoints. These answer 429 with `Retry-After`.
2. **A step in the Application pipeline** (ADR 0002) for signed-in work:
   - per credential (token), a general limit;
   - per user, by cost: writes, board loads, search and lists, log queries, uploads, creating credentials, key checks, exports.

   An exceeded limit returns `rate_limit.exceeded` with the waiting time. REST turns it into 429 with `Retry-After`; MCP turns it into an error the agent can read.

Sign-in protection:

- **Wrong passwords** are counted per username and per IP address over a sliding 15 minutes. Past a threshold, each further attempt must wait twice as long as the previous one, up to 5 minutes. There is no lockout.
- **Wrong 2FA codes** are counted per user, wherever they are entered (sign-in, re-authentication, reset completion, disabling 2FA, regenerating recovery codes). Delays grow up to 1 hour, and the count is stored on the user row so a restart doesn't reset it. The per-device counters of known devices are stored too. A pending sign-in also ends after 5 wrong codes (ADR 0012).
- **Known devices:** a successful sign-in leaves a signed, long-lived cookie with the user's ID, a device ID and the user's device stamp. Attempts carrying a valid one for the user being signed in are counted **per device** instead of per username, per IP address and per user. This is OWASP's "device cookie" technique.
  - The real user isn't slowed down on their usual devices, whoever is attacking their username or their 2FA.
  - Colleagues behind one IP address don't slow each other down, neither with failures nor with the per-IP request limit on the sign-in steps, which also counts known devices per device.
  - A stolen device cookie is limited on its own, like a username, and stops counting when the device stamp changes: on a password change or reset, "sign out everywhere", and account deletion.

Expensive work:

- **A work limiter** (`IWorkLimiter`, a semaphore with a bounded queue per kind of work) caps concurrency: password hashing at the number of CPU cores, image processing at 1, OAuth client metadata fetches at 4, exports at 2. A full queue, or a wait over 10 seconds, returns `server.busy`: HTTP 503 with `Retry-After`, or an MCP error.

Housekeeping:

- **Bounded memory:** counters for idle keys expire, and the number of tracked keys is capped. Trying millions of names can't exhaust memory.
- **Defaults** are listed in the architecture document and can be changed through environment variables.
- **A test** drags 50 times in quick succession and checks that no limit is hit.

## Alternatives considered

- **Middleware only.** It can't answer with MCP errors, and can't count per user across REST and MCP.
- **A shared store such as Redis.** Unnecessary with one instance (§4.2), and an extra container.
- **Account lockout.** Forbidden (§6.4): it would let anyone lock out anyone.
- **CAPTCHAs.** No external services, poor accessibility, and they don't stop targeted throttling of a victim.
- **Exempting known devices from the per-username limit only.** Leaves colleagues behind one IP slowing each other down. Exempting them from every limit instead would give a stolen device cookie unlimited guesses; counting per device does neither.
- **All counters in the database.** Survives restarts, but adds a write to every failed attempt. Only the 2FA counters need it, because only there does a restart help an attacker who already holds the password.
- **Larger thread pools or more memory instead of a work limiter.** Moves the limit without making it predictable on a small server.

## Consequences

- Most counters reset when the app restarts — acceptable for throttling, and documented. The 2FA counters don't.
- All limits apply equally to every channel, so switching channels never resets them (§14.3).
- A user signing in from a new browser while being attacked can still be slowed down; the caps limit the impact.
- Under a burst, some requests get a quick 503 instead of every request getting slow.
