# 0034. The Content Security Policy allows inline styles

- **Status:** Accepted (2026-11-24)
- **Date:** 2026-11-24
- **Related:** requirements §13.5, §14.3 · architecture: [Security](../architecture.md#22-security), [Frontend](../architecture.md#23-frontend), [Risks](../architecture.md#32-risks) · ADR 0022

## Context

Flowe's Content Security Policy decides what the web app may load and run. Injected scripts are the main threat it guards against: a script running in Flowe's name could do anything the signed-in user can. Styles are a much smaller threat. They can't run code, and they can't send data to another site, because images, fonts and connections are already limited to Flowe itself.

Libraries add `<style>` elements at runtime. The end-to-end tests fail on any policy violation. Under `style-src 'self'` they found two, both from React Aria Components (ADR 0022):

| Source | Stylesheet | Purpose |
|---|---|---|
| `usePress`, on the first pressable element | `[data-react-aria-pressable] { touch-action: pan-x pan-y pinch-zoom; }` | Taps on buttons and menu items aren't delayed by the browser's wait for a double-tap zoom (§13.5) |
| `usePreventScroll`, while an overlay is open in mobile Safari | `* { overscroll-behavior: contain; }` | Scrolling inside a menu or dialog doesn't scroll the page behind it |

Other libraries, and later versions of React Aria, may inject more.

## Decision

- **`style-src 'self' 'unsafe-inline'`:** `<style>` elements and `style` attributes are allowed. Stylesheets from other origins are not.
- **Everything else stays as it is:** `script-src 'self'` with no inline scripts, and nothing loaded from other origins.
- **The policy lives in one place,** `Flowe.Web/Hosting/SecurityHeaders.cs`. The integration tests compare the header with the exact policy, and the end-to-end tests still fail on any violation.

## Alternatives considered

- **Allowing each injected stylesheet by the SHA-256 hash of its text.** This allows exactly the known texts and nothing else. But the server code would have to know the internals of the frontend's libraries. Every library that injects a style, and every update that changes one, would need a new hash, all to guard against restyling, the one style-based attack the rest of the policy doesn't already stop.
- **A nonce per response.** React Aria supports one, read from a `<meta property="csp-nonce">` element. But `index.html` is a static file. Every page load would need server-side rendering of the HTML to place a fresh nonce in it, and the nonce would also allow anything else that reads it.
- **The same rules in Flowe's own stylesheet, and a dummy element with React Aria's style ID,** so React Aria believes its style is present and injects nothing. This depends on React Aria's internal element ID and copies its rules. If either changed in an update, the copy would silently drift from the original.
- **Living with the violations.** The browser would refuse the styles. Taps on touch screens would be delayed, and overlays in mobile Safari would let the page behind them scroll. Every page load would also log errors, which would hide real violations.

## Consequences

- Touch interaction and overlays behave as React Aria intends. Libraries that inject styles work without any change to the policy.
- If an attacker manages to put markup into the page despite React's escaping and the Markdown sanitizer, they can also add styles. Those styles can hide or restyle parts of the page. They can't run scripts, load anything from another site, or send data there.
- The end-to-end tests still catch anything else a library needs beyond the policy: inline scripts, or scripts, fonts, images, styles or connections from other origins. Any such relaxation needs a new decision.
