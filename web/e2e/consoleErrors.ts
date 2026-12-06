// SPDX-License-Identifier: AGPL-3.0-or-later

import type { Page } from '@playwright/test';

/**
 * Errors the browser reports on the console are expected only from these, which aren't faults:
 * - the sign-in page asks for the session first, which answers 401 before signing in;
 * - WebKit doesn't know the viewport's `interactive-widget` key, which asks the other browsers to
 *   shrink only the visual viewport for the on-screen keyboard, as WebKit does anyway;
 * - Chromium ignores the Cross-Origin-Opener-Policy header of a page served over plain HTTP at an
 *   address other than `localhost`, such as a public URL with the machine's network address.
 */
const expected = [
  (error: string) => error.includes('401'),
  (error: string) =>
    error === 'Viewport argument key "interactive-widget" not recognized and ignored.',
  (error: string) =>
    error.startsWith(
      "The Cross-Origin-Opener-Policy header has been ignored, because the URL's origin was untrustworthy.",
    ),
];

/**
 * Collects the errors the page reports on its console, apart from the expected ones above. The
 * browser reports every Content Security Policy violation there; there must be none, from the
 * app, its font or its components (architecture: Risks).
 */
export function collectConsoleErrors(page: Page): string[] {
  const errors: string[] = [];
  page.on('console', (message) => {
    const text = message.text();
    if (message.type() === 'error' && !expected.some((isExpected) => isExpected(text))) {
      errors.push(text);
    }
  });
  return errors;
}
