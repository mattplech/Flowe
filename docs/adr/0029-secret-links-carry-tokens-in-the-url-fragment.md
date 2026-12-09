# 0029. Secret links carry their token in the URL fragment

- **Status:** Accepted (2026-11-22)
- **Date:** 2026-11-21
- **Revised:** 2026-12-09 (step 3: invite links keep their token in the address bar, so a reload keeps the invitation; [ADR 0044](0044-invite-links-keep-their-token-in-the-address-bar.md) records that decision, and reset links still remove it)
- **Related:** requirements §6.3, §6.6, §14.3 · architecture: [Authentication](../architecture.md#13-authentication), [Security](../architecture.md#22-security)

## Context

Invite links (§6.3) and password reset links (§6.6) hand a secret to one person. Whoever holds a reset link for an account without 2FA can take that account over. The links are single-use and short-lived (§14.3), but where the token *travels* matters too.

A URL has three relevant parts: `https://flowe.example.com/register?invite=abc#invite=abc`.

- The **path** (`/register`) and the **query string** (`?invite=abc`) are sent to the server with every request. Along the way they are written to:
  - the access logs of every proxy in between (Caddy, company proxies, CDNs);
  - Flowe's own request logs, unless they are carefully configured not to;
  - monitoring tools.

  Link-preview bots in chat apps fetch the link too, sending the token to the server and to the bot's operator.
- The **fragment** (`#invite=abc`) is never sent anywhere. Browsers keep it to themselves; it was designed for jumping to a position on the page.

A common misunderstanding: a fragment does not stop a page from loading. *Opening* a link with a fragment loads the page normally; the browser just leaves the fragment out of the request. Only *changing* the fragment of a page that is already open causes no request, which is what in-page anchors rely on.

## Decision

Secret links put their token in the fragment:

- invite: `https://…/register#invite=<token>`
- password reset: `https://…/reset-password#token=<token>`

How the token reaches the server:

1. Opening the link makes the browser request `/register`. The server returns the React app, as it does for every page.
2. The app reads the token from `window.location.hash`.
3. It removes the fragment from the address bar and the history entry with `history.replaceState`, so the token doesn't linger in history, screenshots or over-the-shoulder views.
4. It sends the token in the **body** of an API request: first to check that the link is still valid (to show "this invitation has expired" early), then with the registration or reset form. Request bodies are never logged.
5. The token is consumed only when the form is submitted, never by merely opening the link. Prefetchers and bots therefore can't use it up.

## Alternatives considered

| Approach | Advantages | Disadvantages |
|---|---|---|
| **Query string** (`/register?invite=…`) | Conventional; works without JavaScript | Token sent to the server and recorded in proxy and server logs and monitoring; link-preview bots send it on; leaks through the `Referer` header without a strict referrer policy |
| **Path segment** (`/register/<token>`) | Tidy-looking URL | Same as the query string |
| **Fragment** (chosen) | Never sent to any server or proxy; not in `Referer`; bots don't see it | Needs JavaScript (the app needs it anyway); stays in browser history unless removed (handled); less familiar to developers |
| **Code typed by hand** (no token in the link) | Nothing secret in any URL | Worse experience; a code short enough to type has less entropy and needs stricter rate limiting; typing errors |
| **Query string, swapped for a cookie on first visit** | Clean URL after the first request | The first request still writes the token to logs; more moving parts |

## Consequences

- No access log anywhere between the user and Flowe ever contains a usable invite or reset token, whatever proxies an operator puts in front of Flowe.
- The pages that receive the links must run the read-remove-send sequence above; an end-to-end test covers it.
- Copying the link from the address bar *after* opening it no longer includes the token. That's intended: the link is personal and single-use.
