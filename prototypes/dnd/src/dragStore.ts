// SPDX-License-Identifier: AGPL-3.0-or-later

import { motionValue } from 'motion/react';
import { create } from 'zustand';
import type { Target } from './placement.ts';

// UI-only drag state (architecture: Frontend, "a small Zustand store, outside React rendering").
// Columns subscribe to the parts that concern them, so a new target re-renders only the source
// and target columns. The overlay's position lives in motion values, outside React entirely.

export type DragMode = 'pointer' | 'keyboard' | 'flight';

export interface DragSession {
  taskId: string;
  sourceColumnId: string;
  originIndex: number;
  mode: DragMode;
  target: Target;
  /** The dragged card's slot: its height plus the gap below it. */
  slotSize: number;
  width: number;
  height: number;
  phase: 'dragging' | 'dropping';
}

/** What the overlay draws. It outlives the drag session by two frames, so the card in its new
 * slot is on screen before the overlay goes; it keeps its own size for those frames. */
export interface OverlayState {
  taskId: string;
  width: number;
  /** The point the card hangs from, relative to its top-left corner. */
  pivotX: number;
  pivotY: number;
  /** Drawn as a card of a done column: it was picked up in one. */
  done: boolean;
}

interface UiState {
  drag: DragSession | null;
  overlay: OverlayState | null;
  highlightedTaskId: string | null;
  announcement: string;
  openedTaskKey: string | null;
}

export const useUi = create<UiState>(() => ({
  drag: null,
  overlay: null,
  highlightedTaskId: null,
  announcement: '',
  openedTaskKey: null,
}));

/** The overlay's top-left corner in viewport coordinates. */
export const overlayX = motionValue(0);
export const overlayY = motionValue(0);
/** Fades the overlay out at a column's edge and back in during an off-screen move. */
export const overlayOpacity = motionValue(1);
/** The tilt the dragged card swings towards, in degrees; the overlay follows it with a spring. */
export const overlayTilt = motionValue(0);

/** The gap below each card, part of its slot. */
export const gap = 8;
/** The estimate before any card has been measured. */
const initialEstimate = 112;

/** Measured slot heights by task ID, written by a ResizeObserver on every mounted slot. Cards that
 * have never been mounted use the average measured height, like the virtualizer's estimate. */
export const slotSizes = new Map<string, number>();
let measuredTotal = 0;

function recordSlotSize(taskId: string, size: number): void {
  measuredTotal += size - (slotSizes.get(taskId) ?? 0);
  slotSizes.set(taskId, size);
}

export function slotSize(taskId: string): number {
  return (
    slotSizes.get(taskId) ?? (slotSizes.size > 0 ? measuredTotal / slotSizes.size : initialEstimate)
  );
}

const slotObserver =
  typeof ResizeObserver === 'undefined'
    ? null
    : new ResizeObserver((entries) => {
        for (const entry of entries) {
          const element = entry.target as HTMLElement;
          // Motion's ref doesn't pass on the cleanup a callback ref returns; drop slots that left.
          if (!element.isConnected) {
            slotObserver?.unobserve(element);
            continue;
          }
          const id = element.dataset['slotId'];
          if (id !== undefined && element.dataset['collapsed'] === undefined) {
            recordSlotSize(id, entry.borderBoxSize[0]?.blockSize ?? element.offsetHeight);
          }
        }
      });

export function observeSlot(element: HTMLElement | null): (() => void) | undefined {
  if (!element || !slotObserver) return undefined;
  slotObserver.observe(element);
  return () => {
    slotObserver.unobserve(element);
  };
}

/** Each column registers its scroll container and its list (the element whose top is the
 * content's origin, so a viewport y minus the list's top is a content y, scroll included). */
export interface ColumnElements {
  column: HTMLElement;
  scroller: HTMLElement;
  list: HTMLElement;
}

export const columnElements = new Map<string, ColumnElements>();

/**
 * Positioned columns register how to tell their virtualizer a slot's new height. The dragged
 * card's slot collapses when a drag starts and comes back when it ends; the virtualizer has to
 * know in the same update, or it lays the column out for a frame with the old height, and the
 * placeholder shows below the card and then slides up under it.
 */
export const slotResizers = new Map<string, (taskId: string, size: number) => void>();
