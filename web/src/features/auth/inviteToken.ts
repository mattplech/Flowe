// SPDX-License-Identifier: AGPL-3.0-or-later

/**
 * The token of an invite link, `/register#invite=<token>`. It sits after `#`, which browsers never
 * send to a server (ADR 0029); the page sends it in a request body instead. It stays in the address
 * bar, so reloading the page keeps the invitation (ADR 0044).
 */
export function inviteTokenOf(hash: string): string | undefined {
  const token = new URLSearchParams(hash.replace(/^#/, '')).get('invite');
  return token === null || token === '' ? undefined : token;
}
