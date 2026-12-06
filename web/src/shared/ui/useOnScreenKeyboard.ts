// SPDX-License-Identifier: AGPL-3.0-or-later

import { useEffect, useState, type CSSProperties } from 'react';

/** Less than this is a browser's bar or rounding, not an on-screen keyboard (CSS pixels). */
const minKeyboardHeight = 100;

export interface OnScreenKeyboard {
  open: boolean;
  /** How far below the layout viewport's top the visible area starts. */
  top: number;
  /** How far above the layout viewport's bottom the visible area ends, which is where the keyboard starts. */
  bottom: number;
}

/**
 * Whether the on-screen keyboard is open, measured from the visual viewport. The page's viewport
 * meta tag asks every browser to shrink only the visual viewport for the keyboard
 * (`interactive-widget=resizes-visual`), so the layout viewport keeps its height. Multiplying by
 * the scale keeps pinch zoom from looking like a keyboard.
 */
export function useOnScreenKeyboard(): OnScreenKeyboard {
  const [keyboard, setKeyboard] = useState<OnScreenKeyboard>({ open: false, top: 0, bottom: 0 });
  useEffect(() => {
    const viewport = globalThis.visualViewport;
    if (viewport === null) {
      return;
    }
    const update = () => {
      const layoutHeight = globalThis.innerHeight;
      const open = layoutHeight - viewport.height * viewport.scale >= minKeyboardHeight;
      const top = open ? Math.max(0, viewport.offsetTop) : 0;
      const bottom = Math.max(0, layoutHeight - viewport.height - viewport.offsetTop);
      setKeyboard((current) =>
        current.open === open && current.top === top && current.bottom === bottom
          ? current
          : { open, top, bottom },
      );
    };
    update();
    viewport.addEventListener('resize', update);
    viewport.addEventListener('scroll', update);
    return () => {
      viewport.removeEventListener('resize', update);
      viewport.removeEventListener('scroll', update);
    };
  }, []);
  return keyboard;
}

/**
 * The style that keeps a fixed, full-screen overlay, such as a dialog's, within the area the
 * on-screen keyboard leaves visible. The layout viewport keeps its height while the keyboard is
 * open, so without it the keyboard would cover the overlay's lower part, and a body too short to
 * scroll couldn't bring a field there into view. Once the overlay has shrunk, the field with the
 * focus is scrolled back into view.
 */
export function useOverlayAboveKeyboard(): CSSProperties | undefined {
  const keyboard = useOnScreenKeyboard();
  useEffect(() => {
    if (!keyboard.open) {
      return;
    }
    const frame = requestAnimationFrame(() => {
      const focused = document.activeElement;
      if (focused instanceof HTMLElement && focused.matches(editable)) {
        focused.scrollIntoView({ block: 'nearest' });
      }
    });
    return () => {
      cancelAnimationFrame(frame);
    };
  }, [keyboard.open, keyboard.top, keyboard.bottom]);
  return keyboard.open ? { top: keyboard.top, bottom: keyboard.bottom } : undefined;
}

/** Elements that open the on-screen keyboard while they have focus. */
export const editable = 'input, textarea, [contenteditable]:not([contenteditable="false"])';
