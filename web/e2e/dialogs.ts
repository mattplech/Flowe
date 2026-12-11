// SPDX-License-Identifier: AGPL-3.0-or-later

import type { Page } from '@playwright/test';

/**
 * Waits until every open dialog is fully shown, so axe sees its final colors. A dialog's fade runs
 * on its overlay, an ancestor of the dialog, and on touch devices React Aria holds a new modal at
 * opacity 0 for a few frames, before it sets data-entering, to see whether the on-screen keyboard
 * opens. So each dialog and every ancestor must be opaque, and nothing in or around it animating.
 */
export async function dialogsSettled(page: Page) {
  await page.waitForFunction(() => {
    const dialogs = Array.from(document.querySelectorAll('[role="dialog"]'));
    return (
      dialogs.length > 0 &&
      dialogs.every((dialog: Element) => {
        if (dialog.getAnimations({ subtree: true }).length > 0) {
          return false;
        }
        for (
          let element: Element | null = dialog;
          element !== null;
          element = element.parentElement
        ) {
          if (getComputedStyle(element).opacity !== '1' || element.getAnimations().length > 0) {
            return false;
          }
        }
        return true;
      })
    );
  });
}
