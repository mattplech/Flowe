// SPDX-License-Identifier: AGPL-3.0-or-later

/**
 * Where to go after signing in: the page the user came from, but only if it is a path on this
 * site. Anything else is ignored, so a link to the sign-in page can't send people to another site
 * (architecture: Sign-in and two-factor authentication).
 */
export function safeReturnUrl(value: unknown): string {
  if (typeof value !== 'string' || !isLocalPath(value)) {
    return '/';
  }
  return value;
}

function isLocalPath(value: string): boolean {
  // Browsers treat a backslash like a slash, and "//host" as another site; neither may appear
  // even percent-encoded, in case something decodes the path before following it.
  const decoded = safelyDecoded(value);
  if (decoded === undefined) {
    return false;
  }
  return [value, decoded].every(
    (path) =>
      path.startsWith('/') &&
      !path.startsWith('//') &&
      !path.includes('\\') &&
      !hasControlCharacters(path),
  );
}

function safelyDecoded(value: string): string | undefined {
  try {
    return decodeURIComponent(value);
  } catch {
    return undefined;
  }
}

function hasControlCharacters(value: string): boolean {
  for (let index = 0; index < value.length; index++) {
    const code = value.charCodeAt(index);
    if (code < 0x20 || code === 0x7f) {
      return true;
    }
  }
  return false;
}
