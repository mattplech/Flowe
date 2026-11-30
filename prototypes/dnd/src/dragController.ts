// SPDX-License-Identifier: AGPL-3.0-or-later

import { animate } from 'motion';
import { columnOf, moveTask, useBoard } from './boardStore.ts';
import {
  columnElements,
  slotResizers,
  overlayOpacity,
  overlayTilt,
  overlayX,
  overlayY,
  slotSize,
  useUi,
  type DragMode,
  type DragSession,
} from './dragStore.ts';
import {
  layoutSlots,
  nextTarget,
  scrollToReveal,
  targetIndex,
  type Direction,
  type Slot,
  type Target,
} from './placement.ts';
import { mark, noteMeasuring, startMeasuring, stopMeasuring } from './stats.ts';

// Everything about a drag that doesn't depend on the drag-and-drop library. The adapters for
// @dnd-kit/core and @dnd-kit/react only call startDrag, dropDrag and cancelDrag; the controller
// tracks the pointer itself, works out the target from data, moves the overlay, handles the
// arrow keys and announces positions.

let reducedMotion = false;
let pointer: { x: number; y: number } | null = null;
let grabOffset = { x: 0, y: 0 };
let removeListeners: (() => void) | null = null;
let interruptions: string[] = [];
let announceTimer = 0;
let endedAt = Number.NEGATIVE_INFINITY;

/** When the last drag ended, so the click that ends a mouse drag doesn't open the card. */
export function lastDragEndedAt(): number {
  return endedAt;
}

export function setReducedMotion(value: boolean): void {
  reducedMotion = value;
}

let anchorAtPointer = false;

export function setAnchorAtPointer(value: boolean): void {
  anchorAtPointer = value;
}

const settleTransition = { duration: 0.2, ease: [0.2, 0, 0, 1] as const };
const keyboardTransition = { type: 'spring', stiffness: 700, damping: 50 } as const;

function cardElement(taskId: string): HTMLElement | null {
  return document.querySelector<HTMLElement>(`[data-card-id="${taskId}"]`);
}

function restSizes(columnId: string, draggedId: string): number[] {
  const column = useBoard.getState().columns[columnId];
  if (!column) return [];
  return column.taskIds.filter((id) => id !== draggedId).map(slotSize);
}

function describePosition(taskId: string, target: Target): string {
  const { tasks, columns } = useBoard.getState();
  const column = columns[target.columnId];
  const count = (column?.taskIds.filter((id) => id !== taskId).length ?? 0) + 1;
  return `${tasks[taskId]?.key ?? taskId}, position ${String(target.index + 1)} of ${String(count)} in ${column?.name ?? ''}`;
}

function announce(text: string, delay = 0): void {
  window.clearTimeout(announceTimer);
  if (delay === 0) useUi.setState({ announcement: text });
  else announceTimer = window.setTimeout(() => useUi.setState({ announcement: text }), delay);
}

function collapseSlot(columnId: string, taskId: string): void {
  slotResizers.get(columnId)?.(taskId, 0);
}

function restoreSlot(columnId: string, taskId: string): void {
  slotResizers.get(columnId)?.(taskId, slotSize(taskId));
}

function session(): DragSession | null {
  return useUi.getState().drag;
}

function setTarget(target: Target): void {
  const drag = session();
  if (!drag) return;
  if (drag.target.columnId === target.columnId && drag.target.index === target.index) return;
  mark(target.columnId === drag.target.columnId ? 'new index' : 'new column');
  useUi.setState({ drag: { ...drag, target } });
  announce(describePosition(drag.taskId, target), drag.mode === 'keyboard' ? 0 : 500);
}

/** The target's slot in viewport coordinates, after scrolling its column to show it if needed. */
function revealSlot(
  drag: DragSession,
  target: Target,
  scroll: boolean,
): { left: number; top: number } | null {
  const elements = columnElements.get(target.columnId);
  if (!elements) return null;
  const { placeholder } = layoutSlots(
    restSizes(target.columnId, drag.taskId),
    target.index,
    drag.slotSize,
  );
  const slot: Slot = placeholder ?? { start: 0, size: drag.slotSize };
  if (scroll) {
    elements.column.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    const { scroller, list } = elements;
    const listOffset =
      list.getBoundingClientRect().top - scroller.getBoundingClientRect().top + scroller.scrollTop;
    const inScroller = { start: listOffset + slot.start, size: slot.size };
    scroller.scrollTop = scrollToReveal(inScroller, scroller.scrollTop, scroller.clientHeight, 24);
  }
  const list = elements.list.getBoundingClientRect();
  return { left: list.left, top: list.top + slot.start };
}

function nextFrames(count: number): Promise<void> {
  return new Promise((resolve) => {
    const step = (left: number) => {
      if (left === 0) resolve();
      else
        requestAnimationFrame(() => {
          step(left - 1);
        });
    };
    step(count);
  });
}

function moveOverlay(to: { left: number; top: number }, transition: object): Promise<unknown> {
  if (reducedMotion) {
    overlayX.set(to.left);
    overlayY.set(to.top);
    return Promise.resolve();
  }
  return Promise.all([
    animate(overlayX, to.left, transition),
    animate(overlayY, to.top, transition),
  ]);
}

// ---- Pointer -----------------------------------------------------------------------------------

function columnAt(x: number): string | null {
  let best: string | null = null;
  let bestDistance = Number.POSITIVE_INFINITY;
  for (const [id, { column }] of columnElements) {
    const rect = column.getBoundingClientRect();
    const distance = x < rect.left ? rect.left - x : x > rect.right ? x - rect.right : 0;
    if (distance < bestDistance) {
      best = id;
      bestDistance = distance;
    }
  }
  return best;
}

function updatePointerTarget(): void {
  const drag = session();
  if (!drag || drag.mode !== 'pointer' || drag.phase !== 'dragging' || !pointer) return;
  const columnId = columnAt(pointer.x);
  const elements = columnId === null ? undefined : columnElements.get(columnId);
  if (columnId === null || !elements) return;
  // The probe is the middle of the dragged card, not the pointer: the card hangs from where it
  // was grabbed, and its middle is where the user sees it.
  const probe = overlayY.get() + drag.height / 2 - elements.list.getBoundingClientRect().top;
  const placeholderIndex = drag.target.columnId === columnId ? drag.target.index : -1;
  const index = targetIndex(
    restSizes(columnId, drag.taskId),
    probe,
    placeholderIndex,
    drag.slotSize,
  );
  setTarget({ columnId, index });
}

// ---- Swing (§8.5) -------------------------------------------------------------------------------

// The card tilts with the pointer's horizontal speed, measured here from the pointer's own events
// and smoothed over the last few of them. A per-frame velocity (Motion's useVelocity) drops to
// zero whenever events arrive less often than every 30 ms, as touch events can on a busy phone,
// and the card then barely swings. A finger moves sideways more slowly than a mouse, so touch
// reaches the full tilt at a lower speed.
const maxTilt = 10;
let fullTiltSpeed = 1200;
/**
 * 1 when the card hangs from where it is held (grabbed in its top half, or by the keyboard): the
 * bottom trails behind the movement. -1 when it is held in its bottom half and stands above that
 * point: then the top trails, so the tilt goes the other way.
 */
let swingDirection: 1 | -1 = 1;
let lastSample: { x: number; time: number } | null = null;
let speed = 0;
let settleTimer = 0;

function resetSwing(): void {
  window.clearTimeout(settleTimer);
  lastSample = null;
  speed = 0;
  overlayTilt.set(0);
}

function trackSwing(x: number): void {
  const time = performance.now();
  if (lastSample && time > lastSample.time) {
    const instant = ((x - lastSample.x) / (time - lastSample.time)) * 1000;
    speed = time - lastSample.time > 100 ? instant : speed * 0.5 + instant * 0.5;
  }
  lastSample = { x, time };
  const tilt = Math.max(-maxTilt, Math.min(maxTilt, (speed / fullTiltSpeed) * maxTilt));
  overlayTilt.set(swingDirection * tilt);
  // When the pointer stops, the card settles upright.
  window.clearTimeout(settleTimer);
  settleTimer = window.setTimeout(() => {
    speed = 0;
    overlayTilt.set(0);
  }, 80);
}

/** The board's sideways scroll: auto-scrolling carries the card across the columns while the
 * pointer stands still, and the card swings with that movement too. */
function boardScroll(): number {
  return document.querySelector('.board')?.scrollLeft ?? 0;
}

function onPointerMove(x: number, y: number): void {
  // The card's horizontal position on the board, not on the screen.
  trackSwing(x + boardScroll());
  pointer = { x, y };
  overlayX.set(x - grabOffset.x);
  overlayY.set(y - grabOffset.y);
  updatePointerTarget();
}

// ---- Keyboard ----------------------------------------------------------------------------------

const arrowKeys: Record<string, Direction> = {
  ArrowUp: 'up',
  ArrowDown: 'down',
  ArrowLeft: 'left',
  ArrowRight: 'right',
};

function keyboardMove(direction: Direction): void {
  const drag = session();
  if (!drag || drag.phase !== 'dragging') return;
  const { columns, columnOrder } = useBoard.getState();
  const restLengths = new Map(
    columnOrder.map((id) => [
      id,
      columns[id]?.taskIds.filter((taskId) => taskId !== drag.taskId).length ?? 0,
    ]),
  );
  const target = nextTarget(drag.target, direction, columnOrder, restLengths);
  setTarget(target);
  const slot = revealSlot(drag, target, true);
  if (slot) void moveOverlay(slot, keyboardTransition);
}

// ---- Lifecycle ---------------------------------------------------------------------------------

function listen(mode: DragMode): void {
  const controller = new AbortController();
  const { signal } = controller;
  if (mode === 'pointer') {
    // Capture phase: @dnd-kit/react stops pointermove from propagating past the document.
    // Touch input fires both pointermove and touchmove; each is followed once, by touchmove.
    window.addEventListener(
      'pointermove',
      (event) => {
        if (event.pointerType !== 'touch') onPointerMove(event.clientX, event.clientY);
      },
      { signal, passive: true, capture: true },
    );
    window.addEventListener(
      'touchmove',
      (event) => {
        const touch = event.touches[0];
        if (touch) onPointerMove(touch.clientX, touch.clientY);
      },
      { signal, passive: true, capture: true },
    );
    // A drag that ends without the user letting go was cancelled by the library in reaction to a
    // browser event; the meter lists the last ones seen, with the time since the drag started, so
    // the cause can be found on a device.
    const startedAt = performance.now();
    const seen = (type: string) => {
      interruptions = [
        ...interruptions.slice(-3),
        `${type} at ${String(Math.round(performance.now() - startedAt))} ms`,
      ];
    };
    for (const type of [
      'touchcancel',
      'pointercancel',
      'contextmenu',
      'resize',
      'blur',
      'selectstart',
    ]) {
      window.addEventListener(
        type,
        (event) => {
          seen(type);
          // While a card is dragged, a long press over another card's text must not start a text
          // selection or open the context menu: Chrome for Android then takes the touch over and
          // sends touchcancel, which ends the drag.
          if (type === 'contextmenu' || type === 'selectstart') event.preventDefault();
        },
        { signal, capture: true },
      );
    }
    document.addEventListener(
      'visibilitychange',
      () => {
        seen('visibilitychange');
      },
      { signal },
    );
    // Auto-scrolling moves the cards under a pointer that stands still.
    window.addEventListener(
      'scroll',
      () => {
        if (pointer) trackSwing(pointer.x + boardScroll());
        updatePointerTarget();
      },
      { signal, passive: true, capture: true },
    );
  }
  if (mode === 'keyboard') {
    // A keyboard move glides the overlay to the next slot; the card swings with that movement.
    const stopSwing = overlayX.on('change', (x) => {
      trackSwing(x + boardScroll());
    });
    signal.addEventListener('abort', stopSwing);
    // The arrow keys are handled here, from data, before the library's keyboard sensor sees them;
    // Space, Enter and Escape still reach the sensor, which ends the drag.
    window.addEventListener(
      'keydown',
      (event) => {
        const direction = arrowKeys[event.key];
        if (!direction) return;
        event.preventDefault();
        event.stopImmediatePropagation();
        keyboardMove(direction);
      },
      { signal, capture: true },
    );
  }
  removeListeners = () => {
    controller.abort();
  };
}

export function startDrag(
  taskId: string,
  mode: 'pointer' | 'keyboard',
  point: { x: number; y: number } | null,
): void {
  const column = columnOf(taskId);
  const card = cardElement(taskId);
  if (!column || !card || session()) return;
  const rect = card.getBoundingClientRect();
  const originIndex = column.taskIds.indexOf(taskId);
  overlayX.set(rect.left);
  overlayY.set(rect.top);
  pointer = point;
  grabOffset = point ? { x: point.x - rect.left, y: point.y - rect.top } : { x: 0, y: 0 };
  const target = { columnId: column.id, index: originIndex };
  const heldByBottom = point !== null && grabOffset.y > rect.height / 2;
  swingDirection = heldByBottom ? -1 : 1;
  collapseSlot(column.id, taskId);
  useUi.setState({
    drag: {
      taskId,
      sourceColumnId: column.id,
      originIndex,
      mode,
      target,
      slotSize: slotSize(taskId),
      width: rect.width,
      height: rect.height,
      phase: 'dragging',
    },
    overlay: {
      taskId,
      width: rect.width,
      // Held by the top edge (§8.5), or by the bottom edge when grabbed in the bottom half: at
      // the edge's centre, or where the pointer grabbed it.
      pivotX: point && anchorAtPointer ? grabOffset.x : rect.width / 2,
      pivotY: point && anchorAtPointer ? grabOffset.y : heldByBottom ? rect.height : 0,
      done: column.done,
    },
    openedTaskKey: null,
  });
  resetSwing();
  fullTiltSpeed = window.matchMedia('(pointer: coarse)').matches ? 600 : 1200;
  interruptions = [];
  listen(mode);
  startMeasuring(`${mode} drag`);
  announce(`Picked up ${describePosition(taskId, target)}.`);
}

function finish(drag: DragSession, target: Target, commit: boolean, highlight: boolean): void {
  endedAt = performance.now();
  const moved =
    commit && (target.columnId !== drag.sourceColumnId || target.index !== drag.originIndex);
  mark('drop');
  restoreSlot(drag.sourceColumnId, drag.taskId);
  if (moved) moveTask(drag.taskId, target.columnId, target.index);
  useUi.setState({
    drag: null,
    highlightedTaskId: highlight ? drag.taskId : useUi.getState().highlightedTaskId,
  });
  // The card renders in its new slot on the next frame; the overlay stays until then.
  requestAnimationFrame(() =>
    requestAnimationFrame(() => {
      useUi.setState({ overlay: null });
      if (drag.mode !== 'pointer') cardElement(drag.taskId)?.focus({ preventScroll: true });
    }),
  );
  if (highlight) {
    window.setTimeout(() => {
      if (useUi.getState().highlightedTaskId === drag.taskId)
        useUi.setState({ highlightedTaskId: null });
    }, 2500);
  }
  stopMeasuring();
  announce(
    commit
      ? `Dropped ${describePosition(drag.taskId, target)}.`
      : `Move cancelled. ${describePosition(drag.taskId, target)}.`,
  );
}

function settle(target: Target, commit: boolean): void {
  const drag = session();
  if (!drag || drag.phase !== 'dragging') return;
  removeListeners?.();
  removeListeners = null;
  resetSwing();
  const dropping: DragSession = { ...drag, target, phase: 'dropping' };
  mark('settle');
  useUi.setState({ drag: dropping });
  const slot = revealSlot(dropping, target, true);
  // A card that lands off-screen under reduced motion jumps and is highlighted (§8.5).
  if (!slot || reducedMotion) {
    finish(dropping, target, commit, reducedMotion && commit);
    return;
  }
  void moveOverlay(slot, settleTransition)
    .then(() => {
      // Heights measured during the animation can move the slot; follow it before the swap.
      const settled = revealSlot(dropping, target, false);
      return settled && (settled.left !== slot.left || settled.top !== slot.top)
        ? moveOverlay(settled, { duration: 0.08 })
        : undefined;
    })
    .then(() => {
      finish(dropping, target, commit, false);
    });
}

export function dropDrag(): void {
  const drag = session();
  if (drag) settle(drag.target, true);
}

export function cancelDrag(): void {
  const drag = session();
  if (drag?.mode === 'pointer') {
    noteMeasuring(
      `cancelled${interruptions.length > 0 ? ` after ${interruptions.join(', ')}` : ', no browser event seen'}`,
    );
  }
  if (drag) settle({ columnId: drag.sourceColumnId, index: drag.originIndex }, false);
}

// ---- Off-screen moves (§8.5) -------------------------------------------------------------------

/**
 * Moves a card to a position that may be off-screen, as automatic sorting or a move from the
 * card's menu would: the card glides towards the column's edge, the column jumps to the target
 * area, and the card glides into its slot. Keyboard focus follows the card.
 */
export async function sendTo(taskId: string, columnId: string, index: number): Promise<void> {
  const column = columnOf(taskId);
  const card = cardElement(taskId);
  const elements = columnElements.get(columnId);
  if (!column || !card || !elements || session()) return;
  const rect = card.getBoundingClientRect();
  const originIndex = column.taskIds.indexOf(taskId);
  const target = { columnId, index };
  const drag: DragSession = {
    taskId,
    sourceColumnId: column.id,
    originIndex,
    mode: 'flight',
    target,
    slotSize: slotSize(taskId),
    width: rect.width,
    height: rect.height,
    phase: 'dropping',
  };

  if (reducedMotion) {
    collapseSlot(column.id, taskId);
    useUi.setState({ drag });
    revealSlot(drag, target, true);
    finish(drag, target, true, true);
    return;
  }

  overlayX.set(rect.left);
  overlayY.set(rect.top);
  collapseSlot(column.id, taskId);
  useUi.setState({
    drag,
    overlay: { taskId, width: rect.width, pivotX: rect.width / 2, pivotY: 0, done: column.done },
    openedTaskKey: null,
  });
  startMeasuring('off-screen move');

  const viewport = elements.scroller.getBoundingClientRect();
  const slot = revealSlot(drag, target, false);
  if (!slot) return;
  const below = slot.top > viewport.bottom - drag.height / 2;
  const above = slot.top + drag.height / 2 < viewport.top;
  if (below || above) {
    // Glide out towards the edge the target lies beyond…
    const exit = below ? viewport.bottom - drag.height * 0.3 : viewport.top - drag.height * 0.7;
    const out = { duration: 0.18, ease: 'easeIn' } as const;
    await Promise.all([
      animate(overlayX, slot.left, out),
      animate(overlayY, exit, out),
      animate(overlayOpacity, 0, out),
    ]);
    // …jump to the target area…
    const { scroller, list } = elements;
    const listOffset =
      list.getBoundingClientRect().top - scroller.getBoundingClientRect().top + scroller.scrollTop;
    const slotStart = slot.top - list.getBoundingClientRect().top;
    scroller.scrollTop = listOffset + slotStart - (scroller.clientHeight - drag.height) / 2;
    // …and glide in from the opposite edge, still travelling the same way.
    overlayY.set(below ? viewport.top - drag.height * 0.7 : viewport.bottom - drag.height * 0.3);
  }
  // The jump mounts cards that were never measured; the virtualizer measures them over the next
  // frames, and the slot moves by the difference between estimated and real heights. The card
  // glides in only once the slot has settled, and the column scrolls again if it has to.
  await nextFrames(2);
  const landed = revealSlot(drag, target, true);
  if (landed) {
    const into = { duration: 0.22, ease: 'easeOut' } as const;
    await Promise.all([
      animate(overlayX, landed.left, into),
      animate(overlayY, landed.top, into),
      animate(overlayOpacity, 1, into),
    ]);
  }
  finish(drag, target, true, true);
}
