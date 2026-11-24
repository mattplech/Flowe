// SPDX-License-Identifier: AGPL-3.0-or-later

import { describe, expect, it } from 'vitest';
import { safeReturnUrl } from './returnUrl';

describe('safeReturnUrl', () => {
  it.each(['/', '/p/WEB', '/p/WEB?task=WEB-42', '/settings#security', '/p/%C5%A0'])(
    'keeps the local path %s',
    (path) => {
      expect(safeReturnUrl(path)).toBe(path);
    },
  );

  // The tricky forms the architecture names: protocol-relative, backslashes, encoded slashes and
  // absolute URLs (architecture: Sign-in and two-factor authentication).
  it.each([
    '//evil.example',
    '//evil.example/p/WEB',
    '/\\evil.example',
    '\\\\evil.example',
    '/%2F%2Fevil.example',
    '/%2f%2fevil.example',
    '/%5Cevil.example',
    'https://evil.example',
    'http:evil.example',
    'javascript:alert(1)',
    'evil.example',
    '/p/WEB\n//evil.example',
    '/%E0%A4%A',
    '',
  ])('replaces %j with the start page', (value) => {
    expect(safeReturnUrl(value)).toBe('/');
  });

  it.each([undefined, null, 42, ['/p/WEB']])(
    'replaces a missing or non-text value (%j)',
    (value) => {
      expect(safeReturnUrl(value)).toBe('/');
    },
  );
});
