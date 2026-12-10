// SPDX-License-Identifier: AGPL-3.0-or-later

import clsx from 'clsx';
import { useEffect, useRef } from 'react';
import { createPortal } from 'react-dom';
import {
  flushPendingRemovals,
  pauseRemoval,
  resumeRemoval,
  undoDelayMs,
  undoRemoval,
  usePendingRemovalsStore,
  type PendingRemoval,
} from '../lib';
import { Button } from './Button';
import styles from './UndoPopups.module.css';

/**
 * The "Undo" popups of removals that haven't been sent yet (requirements §8.3, ADR 0041), at the
 * bottom of the window. Each has a line that shrinks with the time left; the countdown waits while
 * the popup is hovered or has keyboard focus. Leaving the page, or the page that shows them, sends
 * what is pending at once.
 *
 * The popups stay usable above an open dialog, such as the task detail dialog they come from. Like
 * React Aria's own toasts, they live in a region on the page's body, outside the app, marked as
 * React Aria's top layer: a modal then leaves it out of its inert area and focus scope, and a click
 * on it doesn't close the dialog. The region stays in place, hidden while empty, so a dialog that
 * opens first knows it.
 */
export function UndoPopups() {
  const removals = usePendingRemovalsStore((state) => state.removals);

  useEffect(() => {
    const onPageHide = () => {
      void flushPendingRemovals({ keepalive: true });
    };
    window.addEventListener('pagehide', onPageHide);
    return () => {
      window.removeEventListener('pagehide', onPageHide);
      void flushPendingRemovals();
    };
  }, []);

  const waiting = removals.filter((removal) => !removal.isSending);
  return createPortal(
    <section
      aria-label="Undo"
      className={clsx(styles.region)}
      data-react-aria-top-layer="true"
      hidden={waiting.length === 0}
    >
      {waiting.map((removal) => (
        <UndoPopup key={removal.id} removal={removal} />
      ))}
    </section>,
    document.body,
  );
}

function UndoPopup({ removal }: { removal: PendingRemoval }) {
  const ref = useRef<HTMLDivElement>(null);
  const { id } = removal;

  // The countdown waits while the pointer is over the popup or the keyboard focus is in it.
  useEffect(() => {
    const popup = ref.current;
    if (popup === null) {
      return;
    }
    const pause = () => {
      pauseRemoval(id);
    };
    const resume = () => {
      if (!popup.matches(':hover') && !popup.contains(document.activeElement)) {
        resumeRemoval(id);
      }
    };
    const leaveFocus = (event: FocusEvent) => {
      if (!popup.contains(event.relatedTarget as Node | null) && !popup.matches(':hover')) {
        resumeRemoval(id);
      }
    };
    popup.addEventListener('pointerenter', pause);
    popup.addEventListener('pointerleave', resume);
    popup.addEventListener('focusin', pause);
    popup.addEventListener('focusout', leaveFocus);
    return () => {
      popup.removeEventListener('pointerenter', pause);
      popup.removeEventListener('pointerleave', resume);
      popup.removeEventListener('focusin', pause);
      popup.removeEventListener('focusout', leaveFocus);
    };
  }, [id]);

  return (
    <div ref={ref} role="status" className={clsx(styles.popup)}>
      <span className={clsx(styles.message)}>{removal.message}</span>
      <Button
        variant="quiet"
        onPress={() => {
          undoRemoval(removal.id);
        }}
      >
        Undo
      </Button>
      <span
        className={clsx(styles.countdown)}
        style={{ animationDuration: `${String(undoDelayMs)}ms` }}
        data-paused={removal.isPaused || undefined}
        aria-hidden
      />
    </div>
  );
}
