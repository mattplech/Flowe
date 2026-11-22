# 0031. Revoking access during a password reset

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-21
- **Related:** requirements §6.4, §6.6, §6.7, §6.9 · architecture: [Setup, registration and reset links](../architecture.md#setup-registration-and-reset-links) · ADR 0010, ADR 0029

## Context

Flowe has no email, so a forgotten password is recovered through a reset link. A user with ManageUsers creates the link and hands it over outside the app (§6.6).

A completed reset signs the user out everywhere and revokes their personal access tokens and OAuth grants. Flowe treats a password change as a sign that the account may have been compromised (§6.4). That leaves two questions:

1. **When should the revocation happen:** when the link is created, or when the reset is completed?
2. **Should tokens be revoked at all,** or only browser sessions?

The two kinds of reset pull in different directions:

- **Most resets are for a forgotten password.** The user may still be signed in on their phone, and scripts or agents may be running with their tokens. Revoking at link creation would break all of that, even if the link is never used and expires after 24 hours.
- **Some resets follow a suspected compromise.** The attacker's sessions and tokens should stop working at once, not when the user gets round to completing the reset, up to 24 hours later.

## Decision

- **Revoke at completion.** Completing the reset sets the new password and revokes all sessions, personal access tokens and OAuth grants in the same transaction.
- **Optionally revoke at creation as well.** The dialog that creates the link has a checkbox, unchecked by default: "Also sign the user out everywhere and revoke their tokens now".
  - It runs the existing "sign a user out everywhere and revoke their tokens" operation (§6.7) in the same transaction as creating the link. No new permission is needed: ManageUsers already allows it, under the same rank rules.
  - Both events are audited. The user's live connections close after the commit.
- **Tokens are revoked, not only sessions.** A token is exactly how an attacker keeps access after the password has been changed.
- **Links outlive no admin.** A reset link records its creator. When the creator is deactivated, deleted, or loses ManageUsers through a role change, their unused reset links are revoked and audited (§6.6). Invite links are handled the same way for ManageInvites (§6.3). A dismissed admin can't keep a way into other accounts.

## Alternatives considered

- **Always revoke when the link is created.** Safe in a compromise, but every forgotten password would break the user's working sessions and automations, often for nothing.
- **No checkbox; the admin uses the separate "sign out everywhere" action.** Works, but the right action is easy to forget at the moment it matters.
- **Keeping links after their creator loses access.** A legitimate reset in progress would survive, but so would a link a dismissed admin kept for later.
- **Keep tokens when the password is reset,** as many developer platforms do. Less disruption, but a stolen token would outlive the password change.

## Consequences

- A user who forgot their password loses nothing until they complete the reset.
- In a suspected compromise, one checkbox cuts off the attacker immediately. The real user stays signed out until they use the link.
- After every reset, the user creates new tokens and reconnects their apps. That's rare, because Flowe never forces password changes (§6.1).
