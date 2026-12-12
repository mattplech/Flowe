// SPDX-License-Identifier: AGPL-3.0-or-later

import { motionValue } from 'motion/react';
import { create } from 'zustand';
import type { Target } from './placement';

// UI-only drag state (architecture: Frontend, "a small Zustand store, outside React rendering").
// Columns subscribe to the parts that concern them, so a new target re-renders only the source
// and target columns. The overlay's position lives in Motion values, outside React entirely.

export type DragMode = 'pointer' | 'keyboard';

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
  /**
   * The card was moved to another place within its own column, which is sorted: reordering needs
   * manual sorting, so the card stays where the sort puts it (requirements §8.4).
   */
  refusedReorder: boolean;
}

/**
 * What the overlay draws. It outlives the drag session by two frames, so the card in its new slot
 * is on screen before the overlay goes; it keeps its own size for those frames.
 */
export interface OverlayState {
  taskId: string;
  width: number;
  /** The point the card hangs from, relative to its top-left corner (requirements §8.5). */
  pivotX: number;
  pivotY: number;
  /** Drawn as a card of the done column: it was picked up in one. */
  isInDoneColumn: boolean;
}

/** A column being dragged by its header (requirements §8.2). */
export interface ColumnDrag {
  columnId: string;
  /** The index among the other movable columns where it would land. */
  index: number;
  width: number;
  /** Where the marker shows that place, in the board's content; none where the column is now. */
  markerLeft: number | null;
}

interface DragState {
  drag: DragSession | null;
  overlay: OverlayState | null;
  columnDrag: ColumnDrag | null;
  /** A card that just landed where the user may not have been looking (requirements §8.5). */
  highlightedTaskId: string | null;
  announcement: string;
  /** A sorted column the user just tried to reorder, which the popup offers to switch to manual (§8.4). */
  sortNoticeColumnId: string | null;
}

export const useDragState = create<DragState>(() => ({
  drag: null,
  overlay: null,
  columnDrag: null,
  highlightedTaskId: null,
  announcement: '',
  sortNoticeColumnId: null,
}));

/** The overlay's top-left corner in viewport coordinates. */
export const overlayX = motionValue(0);
export const overlayY = motionValue(0);
/** The tilt the dragged card swings towards, in degrees; the overlay follows it with a spring. */
export const overlayTilt = motionValue(0);

/** The gap below each card, part of its slot. */
export const slotGap = 8;
/** The estimate before any card has been measured. */
const initialEstimate = 112;

/**
 * Measured slot heights by task ID, written by a ResizeObserver on every mounted slot. Cards that
 * have never been mounted use the average measured height, like the virtualizer's estimate.
 */
const slotSizes = new Map<string, number>();
let measuredTotal = 0;

/** Columns that lay their cards out themselves re-render when one of their slots changes size. */
const sizeListeners = new Map<string, () => void>();

function recordSlotSize(taskId: string, size: number): boolean {
  const previous = slotSizes.get(taskId);
  if (previous === size) {
    return false;
  }
  measuredTotal += size - (previous ?? 0);
  slotSizes.set(taskId, size);
  return true;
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
        const changed = new Set<string>();
        for (const entry of entries) {
          const element = entry.target as HTMLElement;
          const { slotId, columnId } = element.dataset;
          if (slotId === undefined || element.dataset.collapsed !== undefined) {
            continue;
          }
          const size = entry.borderBoxSize[0]?.blockSize ?? element.offsetHeight;
          if (recordSlotSize(slotId, size) && columnId !== undefined) {
            changed.add(columnId);
          }
        }
        for (const columnId of changed) {
          sizeListeners.get(columnId)?.();
        }
      });

/**
 * Measures a slot as it mounts, before the browser paints it, and lays its column out again if
 * the slot isn't as tall as estimated: a column never shows cards at estimated offsets.
 */
export function measureSlot(element: HTMLElement): void {
  const { slotId, columnId } = element.dataset;
  if (
    slotId !== undefined &&
    element.dataset.collapsed === undefined &&
    recordSlotSize(slotId, element.offsetHeight) &&
    columnId !== undefined
  ) {
    const listener = sizeListeners.get(columnId);
    if (listener) {
      listener();
    } else {
      pendingLayouts.add(columnId);
    }
  }
}

/** Keeps a slot's height up to date while it is mounted; returns the function that stops it. */
export function observeSlot(element: HTMLElement): () => void {
  slotObserver?.observe(element);
  return () => {
    slotObserver?.unobserve(element);
  };
}

/** Columns whose slots were measured as they mounted, before the column was listening. */
const pendingLayouts = new Set<string>();

/**
 * Lays a column out again whenever one of its slots is measured at a new height. Slots mount, and
 * are measured, before their column's layout effect registers it, so a column measured meanwhile
 * is laid out again at once.
 */
export function onSlotSizes(columnId: string, listener: () => void): () => void {
  sizeListeners.set(columnId, listener);
  if (pendingLayouts.delete(columnId)) {
    listener();
  }
  return () => {
    if (sizeListeners.get(columnId) === listener) {
      sizeListeners.delete(columnId);
    }
  };
}

/**
 * Each column registers its scroll container and its list (the element whose top is the content's
 * origin, so a viewport y minus the list's top is a content y, scroll included).
 */
export interface ColumnElements {
  column: HTMLElement;
  scroller: HTMLElement;
  list: HTMLElement;
}

export const columnElements = new Map<string, ColumnElements>();

/**
 * Virtualized columns register how to tell their virtualizer a slot's new height. The dragged
 * card's slot collapses when a drag starts and comes back when it ends; the virtualizer has to
 * know in the same update, or it lays the column out for a frame with the old height, and the
 * placeholder shows below the card and then slides up under it (ADR 0039).
 */
export const slotResizers = new Map<string, (taskId: string, size: number) => void>();

/** What the drag controller knows of the board: the cached data, as the board view last rendered it. */
export interface BoardModel {
  /** The columns cards can be dropped in, in board order. */
  columnOrder: readonly string[];
  /** Each column's task IDs as shown: in manual order, or in the user's sort mode when it is sorted. */
  columns: ReadonlyMap<
    string,
    { name: string; isDone: boolean; isSorted: boolean; taskIds: readonly string[] }
  >;
  taskKeys: ReadonlyMap<string, string>;
  /**
   * Where a task dropped into a sorted column lands among the column's other tasks: its sorted
   * place, since it goes to the bottom of the manual order (requirements §8.4).
   */
  landingIndex: (taskId: string, columnId: string) => number;
  /** Saves a move: the task goes to `index` among the target column's other tasks. */
  onMoveTask: (taskId: string, columnId: string, index: number) => void;
  /** Saves a column's move: it goes to `index` among the other movable columns. */
  onMoveColumn: (columnId: string, index: number) => void;
}

let model: BoardModel | null = null;

export function setBoardModel(next: BoardModel | null): void {
  model = next;
  if (
    landing &&
    next?.columns.get(landing.columnId)?.taskIds.indexOf(landing.taskId) === landing.index
  ) {
    land();
  }
}

/**
 * A dropped card waiting for the board to show it at its new place. Until then its old slot stays
 * collapsed and the placeholder open: the board's data reaches React a moment after the drop, and
 * clearing the drag before would show the card in its old place for a frame.
 */
let landing: { taskId: string; columnId: string; index: number; onLanded: () => void } | null =
  null;
let landingTimer = 0;

function land(): void {
  const onLanded = landing?.onLanded;
  landing = null;
  window.clearTimeout(landingTimer);
  onLanded?.();
}

/**
 * Calls `onLanded` once the board view renders the task at `index` in the column; the view
 * registers its model in a layout effect, so that happens before the browser paints. Should the
 * board not change, as when the move can't be shown, it is called after a moment anyway.
 */
export function awaitLanding(
  taskId: string,
  columnId: string,
  index: number,
  onLanded: () => void,
): void {
  if (landing) {
    land();
  }
  landing = { taskId, columnId, index, onLanded };
  landingTimer = window.setTimeout(land, 500);
}

export function boardModel(): BoardModel | null {
  return model;
}
