# 0012. Two-factor authentication on ASP.NET Core Identity

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-20
- **Revised:** 2026-11-24 (password rules: the list of common passwords is replaced by an offline strength estimate with zxcvbn, whose threshold is a setting; [ADR 0036](0036-password-strength-estimated-with-zxcvbn.md) records that decision)
- **Revised:** 2026-12-11 (correction: the instructions for operators moved from the README to [docs/self-hosting.md](../self-hosting.md); the advice to back up the keys volume is there)
- **Related:** requirements §4.1, §6.1, §6.4, §6.5, §6.6, §6.7, §14.3 · architecture: [Authentication](../architecture.md#13-authentication), [Rate limiting](../architecture.md#20-rate-limiting) · ADR 0018, ADR 0036

## Context

- Accounts must be built on ASP.NET Core Identity (§4.1), but Domain must not depend on it (§5.1).
- 2FA uses authenticator apps (TOTP), with 10 single-use recovery codes.
- The requirement can be global, per user or per role, and is enforced differently at sign-in, on the page that is already open, and for tokens (§6.5).
- After a correct password, the 2FA step must be completed within 5 minutes and 5 wrong codes (§6.5).
- There is no hard lockout (§6.4) and no email (§6.1).

Identity's defaults fall short in four ways:

- recovery codes are stored as plain text;
- the authenticator secret is stored unencrypted;
- a valid code can be used more than once within its 30-second window;
- the state between the password step and the 2FA step lives in an encrypted cookie. The server can't count wrong codes against it: replaying the cookie starts the count again.

An attacker who has the password has only the 2FA step left. A code is guessed with a probability of about 3 in a million per attempt, so the number of attempts per day decides how long the account holds.

## Decision

- **Accounts:** an Identity account in Infrastructure shares its ID with the Domain `User`.
  - Identity provides password hashing (PBKDF2), password validation and the 2FA flag. Its cookie sign-in isn't used (ADR 0010).
  - Account lockout is disabled; throttling replaces it (ADR 0018).
- **Password rules:** 12–128 characters, no composition rules. A password must not contain the username and must not appear on an embedded offline list of common passwords (filtered to 12+ characters).
- **Unknown usernames** run a password hash anyway, so the response time doesn't reveal whether an account exists.
- **Username changes by an admin** need re-authentication. The old name stays a sign-in alias of the account for 30 days and can't be taken by anyone else meanwhile; signing in with it shows the new name (§6.1). Names and aliases share one `username_claims` table, whose primary key keeps them unique together.
- **The pending sign-in lives on the server.** A correct password for a user with 2FA inserts a `pending_sign_ins` row: a hash of a random token, the user, the expiry (5 minutes), a count of wrong codes, the IP address. The cookie carries only the token.
  - A wrong code increments the count in the database. At 5, the row is deleted and the user starts again with the password.
  - A correct code deletes the row and creates the session in one transaction, so a pending sign-in completes at most once.
- **Authenticator codes:** a custom Identity token provider built on Otp.NET.
  - It accepts the current code and its immediate neighbours.
  - It remembers the last code used per user and refuses to accept it again.
  - The secret is encrypted with Data Protection before storage.
- **Enrolment:** the new secret is stored as *pending* and becomes active only after the user enters a valid code. Enabling 2FA needs re-authentication (ADR 0010); otherwise someone with a stolen session could enrol their own authenticator and lock the real user out.
- **Recovery codes:** 10 random 80-bit codes in Flowe's own table, stored as hashes, each usable once.
  - Regenerating requires a 2FA code and replaces all of them.
  - Admins can never see or create them (§6.5).
- **Wrong codes are throttled per user, wherever they are entered:** sign-in, re-authentication, completing a reset, disabling 2FA, regenerating recovery codes. Delays grow up to 1 hour, and the counter is stored on the user row, so a restart doesn't reset it. Known devices are counted per device instead (ADR 0018).
- **Warning after failed attempts:** the user row also counts wrong codes entered after a correct password since the last successful sign-in. After the next successful sign-in, the user sees how many there were and when the last one happened, with advice to change the password (§6.5).
- **Who must have 2FA:** the global setting, the per-user flag, or the System Admin or Super Admin role.
- **Enforcement:**
  - **At sign-in:** a user who must enrol gets a *restricted* session. The server refuses everything except enrolment, loading the session and signing out.
  - **While signed in** (§6.5): endpoints that load a page (board, project list, My tasks, admin lists, settings, activity, trash, archive) refuse with `auth.two_factor_enrolment_required`, and the web app opens enrolment. Requests from the open page continue.
  - **Tokens:** personal and OAuth tokens of such a user are refused with the same error until enrolment is complete.
  - **System permissions** stay inactive until enrolment, on every channel.
- **Disabling and resetting:**
  - Disabling 2FA requires the password and a code, and is refused while 2FA is required.
  - A reset by a Super Admin removes the secret and the recovery codes, and needs re-authentication; nobody can reset their own. The user row records when it happened, and the user sees a notice at their next sign-in.

## Alternatives considered

- **Identity's default token provider and recovery-code storage.** Plain-text codes and no replay protection.
- **Identity's two-factor cookie for the pending sign-in.** No server-side state, but a limit on wrong codes can't be enforced against a replayed cookie.
- **Authentication without Identity.** Violates §4.1.
- **Enforcing enrolment only in the browser app.** Not a server-side guarantee. Refusing every request instead would interrupt the open page, which §6.5 forbids.
- **Throttling 2FA only per IP address.** An attacker who has the password could spread code guesses over many addresses.
- **Delays capped at 5 minutes, as for passwords.** About 290 guesses a day, roughly a 30% chance of guessing a code within a year. A 1-hour cap allows about 24 a day, roughly 3% a year, and the warning tells the user long before that.

## Consequences

- Losing the Data Protection keys makes stored authenticator secrets unreadable. The self-hosting guide ([docs/self-hosting.md](../self-hosting.md)) tells operators to back up the keys volume together with the database.
- Replay protection costs one database write per successful code; each wrong code costs one too.
- A user who mistypes their code many times on a new device waits up to an hour. On their usual devices, they don't (ADR 0018).
- Endpoints that count as page loads are marked explicitly, and a test lists them, so new pages aren't forgotten.
