// SPDX-License-Identifier: AGPL-3.0-or-later

const groupLength = 4;
const groups = 3;
const codeLength = groupLength * groups;

/** The longest formatted setup code, XXXX-XXXX-XXXX. */
export const setupCodeMaxLength = codeLength + groups - 1;

/**
 * Formats a setup code as it is typed or pasted: capital letters and digits only, in groups of
 * four joined by hyphens (XXXX-XXXX-XXXX). A hyphen follows a full group as soon as it is typed,
 * but not while characters are deleted, so Backspace can remove it.
 */
export function formatSetupCode(input: string, previous = ''): string {
  const characters = input
    .replace(/[^0-9a-z]/gi, '')
    .toUpperCase()
    .slice(0, codeLength);
  const formatted = (characters.match(/.{1,4}/g) ?? []).join('-');
  const grew = input.length > previous.length;
  const groupJustFilled =
    characters.length > 0 &&
    characters.length < codeLength &&
    characters.length % groupLength === 0;
  return grew && groupJustFilled ? `${formatted}-` : formatted;
}
