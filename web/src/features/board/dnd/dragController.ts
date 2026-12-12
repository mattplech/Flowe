// SPDX-License-Identifier: AGPL-3.0-or-later

import { animate } from 'motion';
import { prefersReducedMotion } from '../../../shared/lib';
import {
  awaitLanding,
  boardModel,
  columnElements,
  overlayTilt,
  overlayX,
  overlayY,
  slotResizers,
  slotSize,
  useDragState,
  type DragMode,
  type DragSession,
} from './dragStore';
import {
  layoutSlots,
  nextTarget,
  scrollToReveal,
  targetIndex,
  type Direction,
  type Slot,
  type Target,
} from './placement';

// Everything about dragging a card that doesn't depend on the drag-and-drop library (ADR 0039).
// @dnd-kit/core only calls startDrag, dropDrag and cancelDrag; the controller follows the pointer
// itself, works out the target from data, moves the overlay, handles the arrow keys and announces
// positions. The board's data comes from the board view (boardModel), and a drop hands the move
// to it to save.

let reducedMotion = false;
let pointer: { x: number; y: number } | null = null;
let grabOffset = { x: 0, y: 0 };
let removeListeners: (() => void) | null = null;
let announceTimer = 0;
let highlightTimer = 0;
let endedAt = Number.NEGATIVE_INFINITY;

/** When the last drag ended, so the click that ends a mouse drag doesn't open the card. */
export function lastDragEndedAt(): number {
  return endedAt;
}

const settleTransition = { duration: 0.2, ease: [0.2, 0, 0, 1] as const };
const keyboardTransition = { type: 'spring', stiffness: 700, damping: 50 } as const;

function cardElement(taskId: string): HTMLElement | null {
  return document.querySelector<HTMLElement>(`[data-card-id="${taskId}"]`);
}

function restIds(columnId: string, draggedId: string): string[] {
  return (boardModel()?.columns.get(columnId)?.taskIds ?? []).filter((id) => id !== draggedId);
}

function restSizes(columnId: string, draggedId: string): number[] {
  return restIds(columnId, draggedId).map(slotSize);
}

function describePosition(taskId: string, target: Target): string {
  const model = boardModel();
  const column = model?.columns.get(target.columnId);
  const total = restIds(target.columnId, taskId).length + 1;
  return `${model?.taskKeys.get(taskId) ?? 'Task'}, position ${String(target.index + 1)} of ${String(total)} in ${column?.name ?? 'the column'}`;
}

export function announce(text: string, delay = 0): void {
  window.clearTimeout(announceTimer);
  if (delay === 0) {
    useDragState.setState({ announcement: text });
  } else {
    announceTimer = window.setTimeout(() => {
      useDragState.setState({ announcement: text });
    }, delay);
  }
}

function session(): DragSession | null {
  return useDragState.getState().drag;
}

/**
 * In a sorted column the card can only go where the sort puts it (requirements §8.4): back to its
 * own place in its own column, or to its sorted place in another. None in a column in manual order.
 */
function sortedPlace(drag: DragSession, columnId: string): number | null {
  const model = boardModel();
  if (!model?.columns.get(columnId)?.isSorted) {
    return null;
  }
  return columnId === drag.sourceColumnId
    ? drag.originIndex
    : model.landingIndex(drag.taskId, columnId);
}

function setRefusedReorder(refused: boolean): void {
  const drag = session();
  if (drag && drag.refusedReorder !== refused) {
    useDragState.setState({ drag: { ...drag, refusedReorder: refused } });
  }
}

function setTarget(target: Target): void {
  const drag = session();
  if (!drag) {
    return;
  }
  if (drag.target.columnId === target.columnId && drag.target.index === target.index) {
    return;
  }
  useDragState.setState({ drag: { ...drag, target } });
  // A pointer passes many places on its way; only the one it rests on is announced.
  announce(describePosition(drag.taskId, target), drag.mode === 'keyboard' ? 0 : 500);
}

/** The target's slot in viewport coordinates, after scrolling its column to show it if asked. */
function revealSlot(
  drag: DragSession,
  target: Target,
  scroll: boolean | 'vertically',
): { left: number; top: number } | null {
  const elements = columnElements.get(target.columnId);
  if (!elements) {
    return null;
  }
  const { placeholder } = layoutSlots(
    restSizes(target.columnId, drag.taskId),
    target.index,
    drag.slotSize,
  );
  const slot: Slot = placeholder ?? { start: 0, size: drag.slotSize };
  if (scroll) {
    if (scroll !== 'vertically') {
      elements.column.scrollIntoView({ block: 'nearest', inline: 'nearest' });
    }
    const { scroller, list } = elements;
    const listOffset =
      list.getBoundingClientRect().top - scroller.getBoundingClientRect().top + scroller.scrollTop;
    const inScroller = { start: listOffset + slot.start, size: slot.size };
    scroller.scrollTop = scrollToReveal(inScroller, scroller.scrollTop, scroller.clientHeight, 24);
  }
  const list = elements.list.getBoundingClientRect();
  return { left: list.left, top: list.top + slot.start };
}

/**
 * Phones: where the board comes to rest with the column in view, as scroll snapping places it
 * (requirements §13.5), or none where the board doesn't snap. Snapping is off during a drag, so a
 * board left anywhere else would jump there when the drag ends, after the card has landed.
 */
function snapScrollLeft(columnId: string): number | null {
  const board = document.querySelector<HTMLElement>('[data-board-scroller]');
  const column = columnElements.get(columnId)?.column;
  if (!board || !column) {
    return null;
  }
  // The last column snaps as part of its group with "Add column", which carries the alignment.
  let area: HTMLElement = column;
  let align = getComputedStyle(column).scrollSnapAlign.split(' ').at(-1) ?? 'none';
  if (align === 'none' && column.parentElement && column.parentElement !== board) {
    area = column.parentElement;
    align = getComputedStyle(area).scrollSnapAlign.split(' ').at(-1) ?? 'none';
  }
  if (align === 'none') {
    return null;
  }
  const boardStyle = getComputedStyle(board);
  const paddingLeft = Number.parseFloat(boardStyle.scrollPaddingLeft) || 0;
  const paddingRight = Number.parseFloat(boardStyle.scrollPaddingRight) || 0;
  const marginLeft = Number.parseFloat(getComputedStyle(area).scrollMarginLeft) || 0;
  const box = board.getBoundingClientRect();
  const rect = area.getBoundingClientRect();
  const left = rect.left - marginLeft;
  const offset =
    align === 'start'
      ? left - (box.left + paddingLeft)
      : align === 'end'
        ? rect.right - (box.right - paddingRight)
        : (left + rect.right) / 2 -
          (box.left + paddingLeft + (box.width - paddingLeft - paddingRight) / 2);
  return Math.max(0, Math.min(board.scrollWidth - board.clientWidth, board.scrollLeft + offset));
}

/**
 * Phones: settles the card into its slot while the board glides to where it snaps, the card
 * following its slot as the board moves, so the drop ends where snapping leaves the board.
 */
function settleSnapping(
  dropping: DragSession,
  target: Target,
  scrollLeft: number,
): Promise<unknown> {
  const board = document.querySelector<HTMLElement>('[data-board-scroller]');
  if (!board) {
    return Promise.resolve();
  }
  const fromScroll = board.scrollLeft;
  const fromX = overlayX.get();
  const fromY = overlayY.get();
  const follow = (progress: number) => {
    board.scrollLeft = fromScroll + (scrollLeft - fromScroll) * progress;
    const slot = revealSlot(dropping, target, false);
    if (slot) {
      overlayX.set(fromX + (slot.left - fromX) * progress);
      overlayY.set(fromY + (slot.top - fromY) * progress);
    }
  };
  if (reducedMotion) {
    follow(1);
    return Promise.resolve();
  }
  return Promise.resolve(animate(0, 1, { ...settleTransition, onUpdate: follow }));
}

const exitTransition = { duration: 0.12, ease: [0.4, 0, 1, 1] as const };

/**
 * Where the card leaves its column's view towards a slot out of view, as when sorting places it
 * at position 480 (requirements §8.5): halfway past the column's edge in the slot's direction.
 * None when the slot is in view.
 */
function outOfView(
  drag: DragSession,
  target: Target,
): { direction: 'up' | 'down'; exit: { left: number; top: number } } | null {
  const elements = columnElements.get(target.columnId);
  const slot = revealSlot(drag, target, false);
  if (!elements || !slot) {
    return null;
  }
  const view = elements.scroller.getBoundingClientRect();
  const direction =
    slot.top + drag.height <= view.top ? 'up' : slot.top >= view.bottom ? 'down' : null;
  const exit = direction === null ? null : edgeOf(target.columnId, drag, direction);
  return direction === null || exit === null ? null : { direction, exit };
}

/** The card halfway past the top or bottom edge of a column's view. */
function edgeOf(
  columnId: string,
  drag: DragSession,
  edge: 'up' | 'down',
): { left: number; top: number } | null {
  const elements = columnElements.get(columnId);
  if (!elements) {
    return null;
  }
  const view = elements.scroller.getBoundingClientRect();
  const left = elements.list.getBoundingClientRect().left;
  return { left, top: (edge === 'up' ? view.top : view.bottom) - drag.height / 2 };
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

// ---- Pointer ----------------------------------------------------------------------------------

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
  if (drag?.mode !== 'pointer' || drag.phase !== 'dragging' || !pointer) {
    return;
  }
  const columnId = columnAt(pointer.x);
  const elements = columnId === null ? undefined : columnElements.get(columnId);
  if (columnId === null || !elements) {
    return;
  }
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
  const fixed = sortedPlace(drag, columnId);
  setRefusedReorder(fixed !== null && columnId === drag.sourceColumnId && index !== fixed);
  setTarget({ columnId, index: fixed ?? index });
}

// ---- Swing (requirements §8.5) -----------------------------------------------------------------

// The card tilts with its horizontal speed over the board, measured from the pointer's own events
// and smoothed over the last few of them. A per-frame velocity drops to zero whenever events
// arrive less often than every 30 ms, as touch events can on a busy phone. A finger moves sideways
// more slowly than a mouse, so touch reaches the full tilt at a lower speed (ADR 0039).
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
  // When the movement stops, the card settles upright.
  window.clearTimeout(settleTimer);
  settleTimer = window.setTimeout(() => {
    speed = 0;
    overlayTilt.set(0);
  }, 80);
}

/**
 * The board's sideways scroll: auto-scrolling carries the card across the columns while the
 * pointer stands still, and the card swings with that movement too.
 */
function boardScroll(): number {
  return document.querySelector('[data-board-scroller]')?.scrollLeft ?? 0;
}

function onPointerMove(x: number, y: number): void {
  // The card's horizontal position on the board, not on the screen.
  trackSwing(x + boardScroll());
  pointer = { x, y };
  overlayX.set(x - grabOffset.x);
  overlayY.set(y - grabOffset.y);
  updatePointerTarget();
}

// ---- Keyboard ---------------------------------------------------------------------------------

const arrowKeys: Partial<Record<string, Direction>> = {
  ArrowUp: 'up',
  ArrowDown: 'down',
  ArrowLeft: 'left',
  ArrowRight: 'right',
};

function keyboardMove(direction: Direction): void {
  const drag = session();
  const model = boardModel();
  if (!drag || !model || drag.phase !== 'dragging') {
    return;
  }
  // Only columns on screen take a card; a collapsed done column doesn't (requirements §8.1).
  const columnOrder = model.columnOrder.filter((id) => columnElements.has(id));
  const restLengths = new Map(columnOrder.map((id) => [id, restIds(id, drag.taskId).length]));
  const next = nextTarget(drag.target, direction, columnOrder, restLengths);
  const fixed = sortedPlace(drag, next.columnId);
  const target = fixed === null ? next : { ...next, index: fixed };
  const refused =
    fixed !== null && next.columnId === drag.sourceColumnId && next.index !== drag.target.index;
  setRefusedReorder(refused);
  setTarget(target);
  if (refused) {
    announce(reorderRefusal(next.columnId));
  }
  const slot = revealSlot(drag, target, true);
  if (slot) {
    void moveOverlay(slot, keyboardTransition);
  }
}

/** What the popup says, for screen readers when the keyboard tries to reorder a sorted column. */
function reorderRefusal(columnId: string): string {
  const name = boardModel()?.columns.get(columnId)?.name ?? 'This column';
  return `${name} is sorted. Reordering its cards needs manual sorting.`;
}

// ---- Lifecycle --------------------------------------------------------------------------------

function listen(mode: DragMode): void {
  const controller = new AbortController();
  const { signal } = controller;
  if (mode === 'pointer') {
    // Touch input fires both pointermove and touchmove; each is followed once, by touchmove.
    window.addEventListener(
      'pointermove',
      (event) => {
        if (event.pointerType !== 'touch') {
          onPointerMove(event.clientX, event.clientY);
        }
      },
      { signal, passive: true, capture: true },
    );
    window.addEventListener(
      'touchmove',
      (event) => {
        const touch = event.touches[0];
        if (touch) {
          onPointerMove(touch.clientX, touch.clientY);
        }
      },
      { signal, passive: true, capture: true },
    );
    // While a card is dragged, a long press over another card's text must not start a text
    // selection or open the context menu: Chrome for Android then takes the touch over and sends
    // touchcancel, which ends the drag (ADR 0039).
    for (const type of ['contextmenu', 'selectstart']) {
      window.addEventListener(
        type,
        (event) => {
          event.preventDefault();
        },
        { signal, capture: true },
      );
    }
    // Auto-scrolling moves the cards under a pointer that stands still.
    window.addEventListener(
      'scroll',
      () => {
        if (pointer) {
          trackSwing(pointer.x + boardScroll());
        }
        updatePointerTarget();
      },
      { signal, passive: true, capture: true },
    );
  } else {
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
        if (!direction) {
          return;
        }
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

/** Picks a card up: with the pointer at `point`, or with the keyboard when there is none. */
export function startDrag(taskId: string, point: { x: number; y: number } | null): void {
  const model = boardModel();
  const sourceColumnId = [...(model?.columns ?? [])].find(([, column]) =>
    column.taskIds.includes(taskId),
  )?.[0];
  const source = sourceColumnId === undefined ? undefined : model?.columns.get(sourceColumnId);
  const card = cardElement(taskId);
  if (sourceColumnId === undefined || !source || !card || session()) {
    return;
  }
  reducedMotion = prefersReducedMotion();
  const mode: DragMode = point ? 'pointer' : 'keyboard';
  const rect = card.getBoundingClientRect();
  const originIndex = source.taskIds.indexOf(taskId);
  overlayX.set(rect.left);
  overlayY.set(rect.top);
  pointer = point;
  grabOffset = point ? { x: point.x - rect.left, y: point.y - rect.top } : { x: 0, y: 0 };
  const target = { columnId: sourceColumnId, index: originIndex };
  // Held in its bottom half, the card stands above the point it is held at (ADR 0039).
  const heldByBottom = point !== null && grabOffset.y > rect.height / 2;
  swingDirection = heldByBottom ? -1 : 1;
  slotResizers.get(sourceColumnId)?.(taskId, 0);
  useDragState.setState({
    drag: {
      taskId,
      sourceColumnId,
      originIndex,
      mode,
      target,
      slotSize: slotSize(taskId),
      width: rect.width,
      height: rect.height,
      phase: 'dragging',
      refusedReorder: false,
    },
    sortNoticeColumnId: null,
    overlay: {
      taskId,
      width: rect.width,
      // Where the pointer grabbed it, or the centre of its top edge when picked up with the keyboard.
      pivotX: point ? grabOffset.x : rect.width / 2,
      pivotY: point ? grabOffset.y : 0,
      isInDoneColumn: source.isDone,
    },
  });
  resetSwing();
  fullTiltSpeed = window.matchMedia('(pointer: coarse)').matches ? 600 : 1200;
  listen(mode);
  announce(`Picked up ${describePosition(taskId, target)}.`);
}

function finish(drag: DragSession, target: Target, commit: boolean): void {
  endedAt = performance.now();
  const moved =
    commit && (target.columnId !== drag.sourceColumnId || target.index !== drag.originIndex);
  // With reduced motion the card jumps into place, so it is highlighted there (requirements §8.5).
  const highlight = moved && reducedMotion;
  const clear = () => {
    slotResizers.get(drag.sourceColumnId)?.(drag.taskId, slotSize(drag.taskId));
    useDragState.setState({
      drag: null,
      highlightedTaskId: highlight ? drag.taskId : useDragState.getState().highlightedTaskId,
    });
    // The card renders in its new slot on the next frame; the overlay stays until then.
    requestAnimationFrame(() =>
      requestAnimationFrame(() => {
        useDragState.setState({ overlay: null });
        if (drag.mode === 'keyboard') {
          cardElement(drag.taskId)?.focus({ preventScroll: true });
        }
      }),
    );
  };
  if (commit && drag.refusedReorder && target.columnId === drag.sourceColumnId) {
    useDragState.setState({ sortNoticeColumnId: drag.sourceColumnId });
  }
  if (moved) {
    // The drag ends once the board shows the card at its new place, not before.
    awaitLanding(drag.taskId, target.columnId, target.index, clear);
    boardModel()?.onMoveTask(drag.taskId, target.columnId, target.index);
  } else {
    clear();
  }
  if (highlight) {
    window.clearTimeout(highlightTimer);
    highlightTimer = window.setTimeout(() => {
      if (useDragState.getState().highlightedTaskId === drag.taskId) {
        useDragState.setState({ highlightedTaskId: null });
      }
    }, 2500);
  }
  announce(
    commit
      ? `Dropped ${describePosition(drag.taskId, target)}.`
      : `Move cancelled. ${describePosition(drag.taskId, target)}.`,
  );
}

function settle(target: Target, commit: boolean): void {
  const drag = session();
  if (drag?.phase !== 'dragging') {
    return;
  }
  removeListeners?.();
  removeListeners = null;
  resetSwing();
  const dropping: DragSession = { ...drag, target, phase: 'dropping' };
  useDragState.setState({ drag: dropping });
  const scrollLeft = snapScrollLeft(target.columnId);
  if (scrollLeft !== null) {
    revealSlot(dropping, target, 'vertically');
    void settleSnapping(dropping, target, scrollLeft).then(() => {
      finish(dropping, target, commit);
    });
    return;
  }
  const away = reducedMotion ? null : outOfView(dropping, target);
  const exit = away === null ? Promise.resolve() : moveOverlay(away.exit, exitTransition);
  void exit
    .then(() => {
      const slot = revealSlot(dropping, target, true);
      if (!slot || reducedMotion) {
        return null;
      }
      if (away !== null) {
        // The column has jumped to the slot; the card comes in from the edge facing its way.
        const entry = edgeOf(target.columnId, dropping, away.direction === 'down' ? 'up' : 'down');
        if (entry !== null) {
          overlayX.set(entry.left);
          overlayY.set(entry.top);
        }
      }
      return moveOverlay(slot, settleTransition).then(() => slot);
    })
    .then((slot) => {
      if (slot === null) {
        return undefined;
      }
      // Heights measured during the animation can move the slot; follow it before the swap.
      const settled = revealSlot(dropping, target, false);
      return settled && (settled.left !== slot.left || settled.top !== slot.top)
        ? moveOverlay(settled, { duration: 0.08 })
        : undefined;
    })
    .then(() => {
      finish(dropping, target, commit);
    });
}

/** Drops the card where its placeholder is. */
export function dropDrag(): void {
  const drag = session();
  if (drag) {
    settle(drag.target, true);
  }
}

/** Puts the card back where it was. */
export function cancelDrag(): void {
  const drag = session();
  if (drag) {
    settle({ columnId: drag.sourceColumnId, index: drag.originIndex }, false);
  }
}
