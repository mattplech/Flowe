// SPDX-License-Identifier: AGPL-3.0-or-later

import type { ComponentType, HTMLAttributes, PropsWithChildren } from 'react';

// What the board needs from a drag-and-drop library: sensors that start and end drags, and
// auto-scrolling. Positions, the overlay, keyboard moves and announcements are the controller's.

export interface CardDrag {
  /** The card: focusable, carries the keyboard sensor and the library's ARIA attributes. */
  rootRef: (element: HTMLElement | null) => void;
  rootProps: HTMLAttributes<HTMLElement>;
  /** The top part: the only place a pointer or touch drag starts (§8.3). */
  handleRef: (element: HTMLElement | null) => void;
  handleProps: HTMLAttributes<HTMLElement>;
}

export interface DndAdapter {
  name: string;
  Provider: ComponentType<PropsWithChildren>;
  useCardDrag: (taskId: string) => CardDrag;
  /** Registers a column's list as a drop area, so auto-scrolling scrolls its column. */
  useColumnDrop: (columnId: string) => (element: HTMLElement | null) => void;
}

export const instructions =
  'To move this task, press Space, then use the arrow keys. Press Space again to drop it, or Escape to cancel. Press Enter to open it.';
