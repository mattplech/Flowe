# 0046. Demo mode enters its sample data through the users' operations

- **Status:** Accepted (2026-12-11)
- **Date:** 2026-12-10
- **Related:** requirements §2.5, §4.6, §5.3 · architecture: [Actor and request context](../architecture.md#actor-and-request-context), [Channels](../architecture.md#channels), [Deployment and operations](../architecture.md#28-deployment-and-operations) · ADR 0002, ADR 0004, ADR 0020, ADR 0026, ADR 0033

## Context

Trying Flowe means completing setup, then creating projects, columns, tasks and other accounts by hand before anything interesting shows. Demo mode (§4.6) starts the app with sample data instead, with one command, and the sample data has to keep up as features arrive (§2.5).

The sample data has to satisfy every rule the app enforces: project and task keys, ordering keys, the done column, "Completed at", project roles and their ranks, assignees who must be members, invitations, invite links. Data that breaks a rule would show the app in states it can't reach otherwise.

How the data gets in decides how much code repeats those rules, and how quickly the demo falls behind the features.

## Decision

**The sample data is entered by running the users' own operations through the pipeline**, one command after another, in the order people would have done it:

1. The demo setup step enters setup mode and completes setup with the code it was given (`CompleteSetup`). The Super Admin then creates invite links (`CreateInviteLink`), with which the other demo users register (`Register`).
2. Each demo user creates projects, columns and tasks, invites the others, accepts invitations and assigns tasks, through `CreateProject`, `CreateColumn`, `UpdateColumn`, `InviteMember`, `AcceptInvitation`, `CreateTask` and the like.

Each command runs in a scope of its own, as an operation from the API does. Its actor is set from code: `Actor.DemoUser`, the demo user on the browser channel, without a credential and with re-authentication as of now. Anonymous commands such as `CompleteSetup` and `Register` run without an actor. A small port in the Application layer, `IRequestRunner`, runs a request in its own scope as a given actor; Infrastructure implements it with the same scope handling as the job scheduler.

**When:** the app runs the demo step at startup, in place of entering setup mode, before background jobs start and before it serves requests (architecture: Deployment and operations, Running). It runs only while `FLOWE_DEMO=true` and only on an installation whose setup hasn't been completed; on one that is already set up, it adds nothing.

**Safeguards:**

- With `FLOWE_DEMO=true`, the app refuses to start unless its public URL is a loopback address, the same rule as for the development database password ([ADR 0033](0033-development-database-passwords-only-for-local-use.md)). The demo accounts share one password that is published in the README and the log, so a demo must never be reachable by anyone else.
- `Actor.DemoUser` is created only by the demo step, which only startup calls. No credential, endpoint or hub produces it.

**2FA:** once 2FA exists (§6.5, step 8 of the delivery plan), the demo accounts are exempt from every 2FA requirement: the enrolment during setup, the requirement for System Admins and Super Admins, the global setting and the per-user requirement. Two conditions together make an account exempt:

- **The account is marked as a demo account,** by the demo step, when it creates the account. A username never makes an account a demo account, so on an installation that was set up without demo mode, where the demo step adds nothing, no account is exempt, even if one is called `john`.
- **Demo mode is on.** The decision whether a user must have 2FA checks it on every request, next to the mark. A database that a demo filled and that is later started without `FLOWE_DEMO=true` treats the demo accounts like any other: the Super Admin is sent to enrolment and can't use system permissions until enrolled.

Demo mode itself runs only at a loopback address, so the exemption never reaches an installation that others can use.

**Where the accounts are shown:** the app writes the accounts and their password to its log at every start in demo mode, and the README lists them. `GET /api/v1/system/status` says only whether demo mode is on (`demo`), so that the sign-in page can say where the accounts are listed; it never carries the accounts or the password.

**The one-command stack:** `docker-compose.demo.yml` extends the services of `docker-compose.yml`, so the images and settings stay defined once. It names its own Compose project, `flowe-demo`, publishes the app on `127.0.0.1:8090` and the database on `127.0.0.1:5433` (for `dotnet run`), and replaces every volume with `tmpfs`, so a start always begins empty and nothing outlives `down`.

## Alternatives considered

- **Seeding through the Domain and the repositories, as one internal use case run by the System actor.** This follows the rule that the System actor runs only internal operations ([ADR 0004](0004-access-channels-and-operation-categories.md)). But it repeats in a second place what every handler does around the Domain: key generation, task numbers, lock order, limits, assignee roles. That copy grows with every feature and drifts from the real one without failing. The activity log would also credit everything to "System".
- **SQL scripts or a database dump loaded at startup.** Quick to load, but they bypass every rule and break silently with each migration. Ordering keys, revisions and log entries would have to be written by hand.
- **A separate tool that fills a running Flowe through the REST API.** Exercises the real API end to end. However, it needs a client of its own, signed-in sessions and the setup code from the log, and it can only start once the app is up, which makes "one command" a script that polls for readiness. Membership operations are browser-only, so it would have to act as a browser anyway.
- **Accounts with random passwords per start, shown only in the log.** Safer if a demo were exposed by mistake, but the loopback-only rule already prevents that. A published password lets the README list the accounts and keeps the demo one command away.
- **Enrolling the demo accounts in 2FA with a published authenticator secret.** Signing in would then need an authenticator app set up from the README, which defeats a demo that is one command away, and a published secret protects nothing.
- **Exempting accounts by their username, or by demo mode alone.** A real installation with a user called `john`, or one started with `FLOWE_DEMO=true` by mistake on a loopback address, would lose 2FA for real accounts. Requiring both the mark and demo mode rules that out.
- **A setup code that the demo shows on the setup page.** The person trying Flowe would still have to fill it in by hand, and the server would be sending a secret to the browser.

## Consequences

- The demo always obeys the current rules: a change that breaks the sample data fails the demo step at startup, which the integration tests start.
- Every feature's slice adds its part of the sample data, by calling its new commands (§2.5).
- The activity and audit logs show the demo users' own work, on the browser channel, as if they had used the app. Their sessions and login history start empty.
- The browser channel now has an actor that no session produced. Operations that read the session (`GetCurrentSession`, `SignOut`, `Reauthenticate`) can't run as it; the demo step doesn't call them.
- Step 8 adds the demo-account mark to users, sets it in the demo step, and checks it with demo mode wherever 2FA is required. Its tests cover both halves: a demo account without demo mode must enrol, and an unmarked account in demo mode must too.
- Startup takes longer in demo mode: each account's password is hashed once, as at registration.
