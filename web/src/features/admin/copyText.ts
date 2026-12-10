// SPDX-License-Identifier: AGPL-3.0-or-later

/**
 * Copies the text of a read-only field to the clipboard, for the Copy button beside it. Browsers
 * offer the Clipboard API only in secure contexts: HTTPS, or `localhost`. Flowe may also be served
 * over plain HTTP on a network address, where the field's text is selected and copied the older
 * way, which every browser still supports.
 *
 * @returns Whether the text was copied. Either way, it is left selected in the field.
 */
export async function copyText(field: HTMLInputElement): Promise<boolean> {
  field.focus();
  field.select();
  if (globalThis.isSecureContext && 'clipboard' in navigator) {
    try {
      await navigator.clipboard.writeText(field.value);
      return true;
    } catch {
      // Refused, for example without the page in focus; the older way may still work.
    }
  }
  // The only way to copy without the Clipboard API, which plain HTTP lacks; deprecated, but kept
  // by every browser for exactly this.
  // eslint-disable-next-line @typescript-eslint/no-deprecated
  return document.execCommand('copy');
}
