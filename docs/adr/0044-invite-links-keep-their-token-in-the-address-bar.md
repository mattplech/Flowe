# 0044. Invite links keep their token in the address bar

- **Status:** Accepted (2026-12-09)
- **Date:** 2026-12-09
- **Related:** requirements §6.3, §14.3 · architecture: [Setup, registration and reset links](../architecture.md#setup-registration-and-reset-links), [Admin area and registration](../architecture.md#admin-area-and-registration) · ADR 0029

## Context

[ADR 0029](0029-secret-links-carry-tokens-in-the-url-fragment.md) puts the token of secret links after `#`, so it never reaches a server, and has the receiving page remove it from the address bar at once with `history.replaceState`, so it doesn't linger in history, screenshots or over-the-shoulder views.

For invite links, the removal costs more than it protects. Registering takes a while: choosing a username and a password strong enough. A reload in the middle of it, by accident or because the page misbehaved, leaves `/register` without the token, and the page then says that registration is by invitation only. The person has to find the message with the link and open it again, and may conclude that the link is broken.

What the removal protects is small for an invite link:

- the link is single-use, expires within days, and is worthless once the account exists;
- the person it was sent to has it anyway, in the message it came in;
- whoever sees it can at most create an account, with no access to any project until someone invites that account to one (§7.4); the admin area shows who used each link.

A password reset link is different: for an account without 2FA, whoever holds it can take that account over (§6.6).

## Decision

- The registration page reads the invite token from `#invite=` and leaves it in the address bar and the history entry. A reload keeps the invitation.
- Everything else in ADR 0029 stays: the token is after `#`, so it never reaches any server or log; it travels only in request bodies; it is used up only when the account is created.
- Once the account is created, the page goes to the sign-in page. The history entry of `/register` keeps the token, which by then can't be used again.
- Password reset links (step 8) aren't affected: their page still removes the token as ADR 0029 decides.

## Alternatives considered

| Approach | Advantages | Disadvantages |
|---|---|---|
| **Keep the token in the address** (chosen) | A reload keeps working; nothing to store | The token shows in the address bar and history until the account exists |
| **Remove it, as ADR 0029 decides** | Not in the address bar or history | A reload loses the invitation; the person has to open the link again |
| **Remove it, but keep it in `sessionStorage` for reloads** | Not in the address bar; a reload in the same tab keeps working | The secret moves into storage scripts can read; a copied or bookmarked address still loses it; more code for little gain |

## Consequences

- Reloading the registration page keeps the invitation.
- The invite token can be seen in the address bar and found in the browser's history until it is used or expires. Both only help someone who already has access to the person's screen or browser.
- Copying the address from the address bar copies a working invite link, like the one that was sent.
